using FinanceTracker.Application.DTOs;

namespace FinanceTracker.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(Guid userId, int month, int year);
}
