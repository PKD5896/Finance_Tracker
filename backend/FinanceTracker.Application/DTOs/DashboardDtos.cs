namespace FinanceTracker.Application.DTOs;

public record DashboardSummaryDto(
    decimal TotalIncome,
    decimal TotalExpenses,
    decimal NetSavings,
    IEnumerable<MonthlyTrendDto> MonthlyTrends,
    IEnumerable<CategorySpendDto> TopExpenseCategories,
    IEnumerable<BudgetStatusDto> BudgetAlerts);

public record MonthlyTrendDto(int Year, int Month, decimal Income, decimal Expenses);
public record CategorySpendDto(string CategoryName, string Color, decimal Amount, double Percentage);
