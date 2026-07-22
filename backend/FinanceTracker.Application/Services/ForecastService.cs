using FinanceTracker.Application.DTOs;
using FinanceTracker.Application.Forecasting;
using FinanceTracker.Application.Interfaces;
using FinanceTracker.Domain.Entities;
using FinanceTracker.Domain.Enums;
using FinanceTracker.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace FinanceTracker.Application.Services;

/// <summary>
/// Assembles the full diagnostic forecast report:
///   - Top-line projections (income, expenses, net savings) with confidence
///   - Per-category forecast with history, trend, confidence band
///   - Backtest series (predicted vs. actual for the last 3 months)
///   - Rule-based insights (trend direction, volatility, savings rate)
///   - Budget overrun risk for active budgets in the target month
/// </summary>
public class ForecastService(
    IRepository<Transaction> transactionRepo,
    IRepository<Category> categoryRepo,
    IRepository<Budget> budgetRepo,
    ILogger<ForecastService> logger) : IForecastService
{
    public async Task<ForecastDto> GetForecastAsync(Guid userId)
    {
        var today = DateTime.UtcNow;
        var next = new DateTime(today.Year, today.Month, 1).AddMonths(1);

        var categories = (await categoryRepo.FindAsync(c => c.UserId == userId)).ToList();
        var allTx = (await transactionRepo.FindAsync(t => t.UserId == userId)).ToList();

        // Group every transaction by (year, month) once.
        var monthsWithData = allTx
            .Select(t => new YearMonth(t.Date.Year, t.Date.Month))
            .Distinct()
            .OrderBy(ym => ym.Sortable)
            .ToList();

        // ---- Per-category forecasts (expenses + income both get categories) ----
        var categoryForecasts = new List<CategoryForecastDto>();
        var allCategoryMape = new List<double>();

        foreach (var category in categories)
        {
            var history = MonthlyHistory(allTx, category.Id, monthsWithData);

            // Skip categories with no history at all.
            if (history.Count == 0 || history.All(h => h.Amount == 0))
                continue;

            var values = history.Select(h => h.Amount).ToList();
            var prediction = ForecastEngine.Predict(values);
            var mape = ComputeCategoryBacktestMape(values);
            allCategoryMape.Add(mape);

            var actualLast = values.Count > 0 ? values[^1] : 0;
            var avg3 = values.TakeLast(3).DefaultIfEmpty(0).Average();

            categoryForecasts.Add(new CategoryForecastDto(
                category.Id,
                category.Name,
                category.Color,
                prediction.Value,
                prediction.ConfidenceLow,
                prediction.ConfidenceHigh,
                actualLast,
                Round(avg3),
                Math.Round(mape, 1),
                prediction.Trend,
                prediction.Confidence,
                history));
        }

        // ---- Top-line aggregates by transaction type ----
        var incomeProjection = ProjectByType(allTx, monthsWithData, TransactionType.Income);
        var expenseProjection = ProjectByType(allTx, monthsWithData, TransactionType.Expense);

        var netLast = incomeProjection.LastMonth - expenseProjection.LastMonth;
        var netAvg3 = incomeProjection.AvgLast3Months - expenseProjection.AvgLast3Months;
        var netPredicted = incomeProjection.Predicted - expenseProjection.Predicted;
        var netLow = incomeProjection.ConfidenceLow - expenseProjection.ConfidenceHigh;
        var netHigh = incomeProjection.ConfidenceHigh - expenseProjection.ConfidenceLow;
        var netChange = netLast == 0 ? 0 : (double)((netPredicted - netLast) / Math.Abs(netLast)) * 100;

        var netProjection = new ProjectionDto(
            Round(netPredicted), Round(netLow), Round(netHigh),
            Round(netLast), Round(netAvg3), Math.Round(netChange, 1));

        // ---- Backtest series ----
        var backtest = BuildBacktest(allTx, monthsWithData);

        // ---- Budget overrun risk for the target month ----
        var budgets = (await budgetRepo.FindAsync(b =>
            b.UserId == userId && b.Year == next.Year && b.Month == next.Month)).ToList();

        var budgetRisks = budgets.Select(b =>
        {
            var cat = categories.FirstOrDefault(c => c.Id == b.CategoryId);
            var prediction = categoryForecasts.FirstOrDefault(f => f.CategoryId == b.CategoryId);
            var predicted = prediction?.Predicted ?? 0;
            var pct = b.LimitAmount > 0 ? (double)(predicted / b.LimitAmount * 100) : 0;
            return new BudgetRiskDto(
                b.Id,
                cat?.Name ?? "Unknown",
                cat?.Color ?? "#94a3b8",
                b.LimitAmount,
                predicted,
                Math.Round(pct, 1),
                predicted > b.LimitAmount);
        }).OrderByDescending(r => r.PredictedUsagePercent).ToList();

        // ---- Diagnostic insights ----
        var insights = BuildInsights(
            incomeProjection, expenseProjection, netProjection,
            categoryForecasts, budgetRisks, monthsWithData.Count);

        // ---- Meta ----
        var overallAccuracy = allCategoryMape.Count > 0
            ? Math.Max(0, 100 - allCategoryMape.Average())
            : 0;

        logger.LogDebug("Forecast assembled: {Months} months of history, {Categories} categories, accuracy={Acc:F1}%",
            monthsWithData.Count, categoryForecasts.Count, overallAccuracy);

        return new ForecastDto(
            next.Month,
            next.Year,
            incomeProjection,
            expenseProjection,
            netProjection,
            categoryForecasts.OrderByDescending(f => f.Predicted),
            backtest,
            insights,
            budgetRisks,
            new ForecastMetaDto(monthsWithData.Count, Math.Round(overallAccuracy, 1), ForecastEngine.ModelVersion));
    }

    // ============================================================
    // Helpers
    // ============================================================

    private record YearMonth(int Year, int Month)
    {
        public int Sortable => Year * 100 + Month;
    }

    /// <summary>
    /// Build the per-category monthly history aligned to the months that
    /// have any data for this user. Categories with no transaction in a
    /// month still get a zero entry, so trend/MA see the gap.
    /// </summary>
    private static List<HistoryPointDto> MonthlyHistory(
        List<Transaction> tx, Guid categoryId, List<YearMonth> months)
    {
        return months.Select(ym =>
        {
            var sum = tx
                .Where(t => t.CategoryId == categoryId && t.Date.Year == ym.Year && t.Date.Month == ym.Month)
                .Sum(t => t.Amount);
            return new HistoryPointDto(ym.Year, ym.Month, Round(sum));
        }).ToList();
    }

    private static ProjectionDto ProjectByType(
        List<Transaction> tx, List<YearMonth> months, TransactionType type)
    {
        var series = months.Select(ym => tx
            .Where(t => t.Type == type && t.Date.Year == ym.Year && t.Date.Month == ym.Month)
            .Sum(t => t.Amount)).ToList();

        var prediction = ForecastEngine.Predict(series);
        var last = series.Count > 0 ? series[^1] : 0;
        var avg3 = series.TakeLast(3).DefaultIfEmpty(0).Average();
        var change = last == 0 ? 0 : (double)((prediction.Value - last) / last) * 100;

        return new ProjectionDto(
            prediction.Value,
            prediction.ConfidenceLow,
            prediction.ConfidenceHigh,
            Round(last),
            Round(avg3),
            Math.Round(change, 1));
    }

    /// <summary>
    /// For each of the last 3 historical months, compute what the
    /// engine would have predicted using only data prior to it.
    /// Lets the UI show "predicted vs actual" for honesty.
    /// </summary>
    private static List<BacktestPointDto> BuildBacktest(List<Transaction> tx, List<YearMonth> months)
    {
        var window = months.TakeLast(Math.Min(6, months.Count)).ToList();
        if (window.Count < 2) return new();

        var points = new List<BacktestPointDto>();
        for (int i = Math.Max(1, window.Count - 3); i < window.Count; i++)
        {
            var target = window[i];
            var priorMonths = window.Take(i).ToList();

            var expHistory = priorMonths.Select(ym => tx
                .Where(t => t.Type == TransactionType.Expense && t.Date.Year == ym.Year && t.Date.Month == ym.Month)
                .Sum(t => t.Amount)).ToList();
            var incHistory = priorMonths.Select(ym => tx
                .Where(t => t.Type == TransactionType.Income && t.Date.Year == ym.Year && t.Date.Month == ym.Month)
                .Sum(t => t.Amount)).ToList();

            var actualExp = tx.Where(t => t.Type == TransactionType.Expense &&
                                          t.Date.Year == target.Year && t.Date.Month == target.Month)
                              .Sum(t => t.Amount);
            var actualInc = tx.Where(t => t.Type == TransactionType.Income &&
                                          t.Date.Year == target.Year && t.Date.Month == target.Month)
                              .Sum(t => t.Amount);

            points.Add(new BacktestPointDto(
                target.Year, target.Month,
                Round(actualExp),
                ForecastEngine.Predict(expHistory).Value,
                Round(actualInc),
                ForecastEngine.Predict(incHistory).Value));
        }
        return points;
    }

    private static double ComputeCategoryBacktestMape(List<decimal> series)
    {
        if (series.Count < 3) return 0;
        var pairs = new List<(decimal Actual, decimal Predicted)>();
        for (int i = 2; i < series.Count; i++)
        {
            var priors = series.Take(i).ToList();
            var pred = ForecastEngine.Predict(priors).Value;
            pairs.Add((series[i], pred));
        }
        return ForecastEngine.Mape(pairs);
    }

    private static List<ForecastInsightDto> BuildInsights(
        ProjectionDto income,
        ProjectionDto expenses,
        ProjectionDto net,
        List<CategoryForecastDto> categories,
        List<BudgetRiskDto> budgetRisks,
        int historyMonths)
    {
        var insights = new List<ForecastInsightDto>();

        // Savings rate
        if (income.Predicted > 0)
        {
            var savingsRate = (double)(net.Predicted / income.Predicted) * 100;
            if (savingsRate >= 30)
                insights.Add(new("positive", "savings",
                    $"Excellent projected savings rate: {savingsRate:F0}%",
                    "You're on track to save a healthy portion of your income next month."));
            else if (savingsRate >= 15)
                insights.Add(new("info", "trending_up",
                    $"Projected savings rate: {savingsRate:F0}%",
                    "Reasonable savings expected. A small reduction in discretionary spend could push you above 20%."));
            else if (savingsRate >= 0)
                insights.Add(new("warning", "warning",
                    $"Low projected savings rate: {savingsRate:F0}%",
                    "Most of your income will be spent. Review the top categories to find room for cuts."));
            else
                insights.Add(new("critical", "error",
                    "Projected to spend more than you earn",
                    $"Expenses are forecast to exceed income by {-net.Predicted:C0}. Consider reducing the largest categories."));
        }

        // Expense trend
        if (expenses.ChangePercent > 15)
            insights.Add(new("warning", "trending_up",
                $"Expenses trending up {expenses.ChangePercent:F0}% vs. last month",
                $"Forecast spend is {expenses.Predicted:C0}, up from {expenses.LastMonth:C0}."));
        else if (expenses.ChangePercent < -15)
            insights.Add(new("positive", "trending_down",
                $"Expenses trending down {Math.Abs(expenses.ChangePercent):F0}% vs. last month",
                $"Forecast spend is {expenses.Predicted:C0}, down from {expenses.LastMonth:C0}."));

        // Income trend
        if (income.ChangePercent < -10 && income.LastMonth > 0)
            insights.Add(new("warning", "trending_down",
                $"Income forecast lower than last month",
                $"Projected {income.Predicted:C0} vs. {income.LastMonth:C0} last month."));
        else if (income.ChangePercent > 10)
            insights.Add(new("positive", "trending_up",
                $"Income trending up {income.ChangePercent:F0}%",
                "Higher income expected next month based on recent payments."));

        // Volatile categories
        var volatile_ = categories.Where(c => c.Trend == "volatile").OrderByDescending(c => c.Predicted).Take(2).ToList();
        foreach (var v in volatile_)
        {
            insights.Add(new("info", "shuffle",
                $"{v.CategoryName} spending is unpredictable",
                $"Predictions for this category vary widely (±{v.ConfidenceHigh - v.Predicted:C0}). Track it closely."));
        }

        // Rising single category
        var biggestRiser = categories
            .Where(c => c.Trend == "rising" && c.AvgLast3Months > 0)
            .OrderByDescending(c => (c.Predicted - c.AvgLast3Months) / c.AvgLast3Months)
            .FirstOrDefault();
        if (biggestRiser is not null)
        {
            insights.Add(new("warning", "north_east",
                $"{biggestRiser.CategoryName} is rising fast",
                $"Forecast {biggestRiser.Predicted:C0} vs. recent avg {biggestRiser.AvgLast3Months:C0}."));
        }

        // Budget overrun warnings (top 2)
        foreach (var risk in budgetRisks.Where(r => r.LikelyToOverrun).Take(2))
        {
            insights.Add(new("critical", "report",
                $"Budget likely to overflow: {risk.CategoryName}",
                $"Predicted {risk.PredictedSpend:C0} on a {risk.BudgetLimit:C0} limit ({risk.PredictedUsagePercent:F0}%)."));
        }

        // Data sufficiency
        if (historyMonths < 3)
            insights.Add(new("info", "info",
                "Limited history available",
                $"Forecast quality improves after a few months of data. You currently have {historyMonths} month(s)."));

        return insights;
    }

    private static decimal Round(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
}
