using FinanceTracker.Domain.Enums;

namespace FinanceTracker.Application.DTOs;

public record BudgetDto(
    Guid Id,
    CategoryDto Category,
    decimal LimitAmount,
    BudgetPeriod Period,
    int Month,
    int Year);

public record CreateBudgetRequest(
    Guid CategoryId,
    decimal LimitAmount,
    BudgetPeriod Period,
    int Month,
    int Year);

public record BudgetStatusDto(
    BudgetDto Budget,
    decimal AmountSpent,
    decimal Remaining,
    double PercentageUsed,
    bool IsOverBudget);
