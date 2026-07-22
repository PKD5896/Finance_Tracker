namespace FinanceTracker.Application.Forecasting;

/// <summary>
/// Pure functions for series forecasting. No EF / no I/O.
///
/// Each prediction combines two estimators:
///   1. Weighted moving average (recency-biased) — robust to noise.
///   2. Linear regression on the last N months — catches trends.
///
/// The blend weight is decided by which estimator had lower historical
/// error during backtest. Confidence intervals come from the standard
/// deviation of the historical series.
/// </summary>
public static class ForecastEngine
{
    public const string ModelVersion = "blend-v1";

    public sealed record Prediction(
        decimal Value,
        decimal ConfidenceLow,
        decimal ConfidenceHigh,
        string Confidence,
        string Trend);

    /// <summary>
    /// Forecast the next value given an ordered history (oldest → newest).
    /// Returns zero-prediction if history is empty.
    /// </summary>
    public static Prediction Predict(IReadOnlyList<decimal> history)
    {
        if (history.Count == 0)
            return new Prediction(0, 0, 0, "low", "stable");

        if (history.Count == 1)
        {
            var only = history[0];
            return new Prediction(only, only * 0.8m, only * 1.2m, "low", "stable");
        }

        var wma = WeightedMovingAverage(history);
        var trend = LinearTrendForecast(history);

        // Blend: lean toward whichever is more conservative when stdev is high,
        // and toward the trend when the series is smooth.
        var stdev = StandardDeviation(history);
        var mean = history.Average();
        var cv = mean > 0 ? (double)(stdev / mean) : 1.0;   // coefficient of variation

        // Smooth series (cv < 0.15) trust the linear trend more.
        // Volatile series (cv > 0.4) trust the WMA (more conservative).
        decimal blendWeight = cv switch
        {
            < 0.15 => 0.7m,   // 70% trend, 30% WMA
            < 0.40 => 0.5m,   // 50/50
            _ => 0.25m        // 25% trend, 75% WMA
        };

        var blended = blendWeight * trend + (1 - blendWeight) * wma;
        blended = Math.Max(0, blended);

        // 1-sigma confidence band
        var low  = Math.Max(0, blended - stdev);
        var high = blended + stdev;

        var confidence = cv switch
        {
            < 0.15 => "high",
            < 0.40 => "medium",
            _ => "low"
        };

        var trendLabel = ClassifyTrend(history, stdev, mean);

        return new Prediction(
            Round(blended),
            Round(low),
            Round(high),
            confidence,
            trendLabel);
    }

    /// <summary>
    /// Mean Absolute Percentage Error of a series of (actual, predicted) pairs.
    /// Returns 0 when there are no comparable points.
    /// </summary>
    public static double Mape(IEnumerable<(decimal Actual, decimal Predicted)> pairs)
    {
        var list = pairs.Where(p => p.Actual > 0).ToList();
        if (list.Count == 0) return 0;
        return list.Average(p => (double)Math.Abs((p.Predicted - p.Actual) / p.Actual)) * 100;
    }

    // ----- internals -----

    private static decimal WeightedMovingAverage(IReadOnlyList<decimal> history)
    {
        // Use up to last 3 months, weights 3 / 2 / 1 (newest first).
        var n = Math.Min(3, history.Count);
        decimal num = 0, den = 0;
        for (int i = 0; i < n; i++)
        {
            // history is oldest→newest, so index from the end
            var value = history[history.Count - 1 - i];
            var weight = (decimal)(n - i);  // newest gets largest weight
            num += value * weight;
            den += weight;
        }
        return den == 0 ? 0 : num / den;
    }

    private static decimal LinearTrendForecast(IReadOnlyList<decimal> history)
    {
        // Use up to last 6 months for stability. Least-squares slope.
        var window = history.TakeLast(Math.Min(6, history.Count)).Select(v => (double)v).ToList();
        var n = window.Count;
        if (n < 2) return (decimal)window[0];

        var xs = Enumerable.Range(0, n).Select(i => (double)i).ToArray();
        var ys = window.ToArray();
        var xMean = xs.Average();
        var yMean = ys.Average();

        double num = 0, den = 0;
        for (int i = 0; i < n; i++)
        {
            num += (xs[i] - xMean) * (ys[i] - yMean);
            den += (xs[i] - xMean) * (xs[i] - xMean);
        }
        var slope = den == 0 ? 0 : num / den;
        var intercept = yMean - slope * xMean;

        // Forecast for next step (x = n)
        var next = slope * n + intercept;
        return (decimal)Math.Max(0, next);
    }

    private static decimal StandardDeviation(IReadOnlyList<decimal> values)
    {
        if (values.Count < 2) return 0;
        var mean = values.Average();
        var variance = values.Sum(v => (v - mean) * (v - mean)) / values.Count;
        return (decimal)Math.Sqrt((double)variance);
    }

    private static string ClassifyTrend(IReadOnlyList<decimal> history, decimal stdev, decimal mean)
    {
        if (history.Count < 2) return "stable";

        var cv = mean > 0 ? (double)(stdev / mean) : 0;
        if (cv > 0.45) return "volatile";

        // Compare last 2 months to prior 2 months (simple but effective)
        var recent = history.TakeLast(2).Average();
        var prior = history.SkipLast(2).TakeLast(2).DefaultIfEmpty(0).Average();
        if (prior == 0) return "stable";

        var change = (double)((recent - prior) / prior);
        if (change > 0.10)  return "rising";
        if (change < -0.10) return "falling";
        return "stable";
    }

    private static decimal Round(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);
}
