using FinanceTracker.Application.DTOs;

namespace FinanceTracker.Application.Interfaces;

public interface IForecastService
{
    Task<ForecastDto> GetForecastAsync(Guid userId);
}
