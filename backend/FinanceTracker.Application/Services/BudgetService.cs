using FinanceTracker.Application.DTOs;
using FinanceTracker.Application.Interfaces;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Domain.Enums;
using FinanceTracker.Domain.Interfaces;

namespace FinanceTracker.Application.Services;

public class BudgetService(
    IRepository<Budget> budgetRepo,
    IRepository<Category> categoryRepo,
    IRepository<Transaction> transactionRepo) : IBudgetService
{
    public async Task<IEnumerable<BudgetStatusDto>> GetStatusAsync(Guid userId, int month, int year)
    {
        var budgets = await budgetRepo.FindAsync(b =>
            b.UserId == userId && b.Month == month && b.Year == year);

        var result = new List<BudgetStatusDto>();
        foreach (var budget in budgets)
        {
            var category = await categoryRepo.GetByIdAsync(budget.CategoryId);
            if (category is null) continue;

            var spent = (await transactionRepo.FindAsync(t =>
                t.UserId == userId &&
                t.CategoryId == budget.CategoryId &&
                t.Type == TransactionType.Expense &&
                t.Date.Month == month && t.Date.Year == year))
                .Sum(t => t.Amount);

            var catDto = new CategoryDto(category.Id, category.Name, category.Type, category.Color, category.IsDefault);
            var budgetDto = new BudgetDto(budget.Id, catDto, budget.LimitAmount, budget.Period, budget.Month, budget.Year);

            result.Add(new BudgetStatusDto(
                budgetDto,
                spent,
                budget.LimitAmount - spent,
                budget.LimitAmount > 0 ? (double)(spent / budget.LimitAmount * 100) : 0,
                spent > budget.LimitAmount));
        }

        return result;
    }

    public async Task<BudgetDto> CreateAsync(Guid userId, CreateBudgetRequest request)
    {
        var category = await categoryRepo.GetByIdAsync(request.CategoryId)
            ?? throw new KeyNotFoundException("Category not found.");
        if (category.UserId != userId) throw new UnauthorizedAccessException();

        var budget = new Budget
        {
            UserId = userId,
            CategoryId = request.CategoryId,
            LimitAmount = request.LimitAmount,
            Period = request.Period,
            Month = request.Month,
            Year = request.Year
        };

        await budgetRepo.AddAsync(budget);
        await budgetRepo.SaveChangesAsync();

        var catDto = new CategoryDto(category.Id, category.Name, category.Type, category.Color, category.IsDefault);
        return new BudgetDto(budget.Id, catDto, budget.LimitAmount, budget.Period, budget.Month, budget.Year);
    }

    public async Task DeleteAsync(Guid userId, Guid id)
    {
        var budget = await budgetRepo.GetByIdAsync(id)
            ?? throw new KeyNotFoundException("Budget not found.");
        if (budget.UserId != userId) throw new UnauthorizedAccessException();
        budgetRepo.Remove(budget);
        await budgetRepo.SaveChangesAsync();
    }
}
