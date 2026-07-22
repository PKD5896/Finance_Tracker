using FinanceTracker.Application.DTOs;
using FinanceTracker.Application.Interfaces;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Domain.Enums;
using FinanceTracker.Domain.Interfaces;

namespace FinanceTracker.Application.Services;

public class DashboardService(
    IRepository<Transaction> transactionRepo,
    IBudgetService budgetService,
    ICacheService cache) : IDashboardService
{
    public async Task<DashboardSummaryDto> GetSummaryAsync(Guid userId, int month, int year)
    {
        var cacheKey = $"dashboard:{userId}:{year}-{month:D2}";
        var cached = await cache.GetAsync<DashboardSummaryDto>(cacheKey);
        if (cached is not null) return cached;

        var allTx = await transactionRepo.FindAsync(t => t.UserId == userId);
        var monthTx = allTx.Where(t => t.Date.Month == month && t.Date.Year == year).ToList();

        var totalIncome = monthTx.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
        var totalExpenses = monthTx.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);

        var monthly = allTx
            .GroupBy(t => new { t.Date.Year, t.Date.Month })
            .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
            .TakeLast(6)
            .Select(g => new MonthlyTrendDto(
                g.Key.Year, g.Key.Month,
                g.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount),
                g.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount)));

        var expensesByCategory = monthTx
            .Where(t => t.Type == TransactionType.Expense)
            .GroupBy(t => t.Category)
            .Select(g => (Category: g.Key, Amount: g.Sum(t => t.Amount)))
            .OrderByDescending(x => x.Amount)
            .Take(5)
            .ToList();

        var topCategories = expensesByCategory.Select(x => new CategorySpendDto(
            x.Category.Name, x.Category.Color, x.Amount,
            totalExpenses > 0 ? (double)(x.Amount / totalExpenses * 100) : 0));

        var budgetAlerts = await budgetService.GetStatusAsync(userId, month, year);
        var overBudget = budgetAlerts.Where(b => b.PercentageUsed >= 80);

        var summary = new DashboardSummaryDto(
            totalIncome, totalExpenses, totalIncome - totalExpenses,
            monthly, topCategories, overBudget);

        await cache.SetAsync(cacheKey, summary, TimeSpan.FromMinutes(5));
        return summary;
    }
}
