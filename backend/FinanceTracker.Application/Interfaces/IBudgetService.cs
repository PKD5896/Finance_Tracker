using FinanceTracker.Application.DTOs;

namespace FinanceTracker.Application.Interfaces;

public interface IBudgetService
{
    Task<IEnumerable<BudgetStatusDto>> GetStatusAsync(Guid userId, int month, int year);
    Task<BudgetDto> CreateAsync(Guid userId, CreateBudgetRequest request);
    Task DeleteAsync(Guid userId, Guid id);
}
