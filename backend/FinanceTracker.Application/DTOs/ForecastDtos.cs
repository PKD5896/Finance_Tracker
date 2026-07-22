namespace FinanceTracker.Application.DTOs;

public record ForecastDto(
    int ForMonth,
    int ForYear,
    ProjectionDto Income,
    ProjectionDto Expenses,
    ProjectionDto NetSavings,
    IEnumerable<CategoryForecastDto> Categories,
    IEnumerable<BacktestPointDto> Backtest,
    IEnumerable<ForecastInsightDto> Insights,
    IEnumerable<BudgetRiskDto> BudgetRisks,
    ForecastMetaDto Meta);

public record ProjectionDto(
    decimal Predicted,
    decimal ConfidenceLow,
    decimal ConfidenceHigh,
    decimal LastMonth,
    decimal AvgLast3Months,
    double ChangePercent);

public record CategoryForecastDto(
    Guid CategoryId,
    string CategoryName,
    string Color,
    decimal Predicted,
    decimal ConfidenceLow,
    decimal ConfidenceHigh,
    decimal ActualLastMonth,
    decimal AvgLast3Months,
    double Mape,
    string Trend,            // "rising" | "falling" | "stable" | "volatile"
    string Confidence,       // "high" | "medium" | "low"
    IEnumerable<HistoryPointDto> History);

public record HistoryPointDto(int Year, int Month, decimal Amount);

public record BacktestPointDto(
    int Year,
    int Month,
    decimal ActualExpenses,
    decimal PredictedExpenses,
    decimal ActualIncome,
    decimal PredictedIncome);

public record ForecastInsightDto(
    string Severity,         // "info" | "positive" | "warning" | "critical"
    string Icon,             // Material icon name
    string Title,
    string Detail);

public record BudgetRiskDto(
    Guid BudgetId,
    string CategoryName,
    string Color,
    decimal BudgetLimit,
    decimal PredictedSpend,
    double PredictedUsagePercent,
    bool LikelyToOverrun);

public record ForecastMetaDto(
    int HistoryMonthsAvailable,
    double OverallAccuracy,  // 100 - mean MAPE across categories
    string ModelVersion);
