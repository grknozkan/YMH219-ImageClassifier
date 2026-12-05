using ImageClassifierApp.Models;

namespace ImageClassifierApp.Services;

/// <summary>
/// Bir klasördeki toplu görüntü tahminlerinin özet istatistiklerini ve sınıf dağılımını hesaplar.
/// </summary>
public sealed record BatchSummaryReport(
    int TotalFiles,
    int SuccessCount,
    int ErrorCount,
    double AverageConfidencePercent,
    long TotalInferenceMs,
    IReadOnlyDictionary<string, int> CategoryDistribution)
{
    public string FormattedSummaryText
    {
        get
        {
            if (TotalFiles == 0)
            {
                return "Henüz toplu tahmin çalıştırılmadı.";
            }

            string dist = CategoryDistribution.Count == 0
                ? "-"
                : string.Join(" · ", CategoryDistribution.Select(kv => $"{kv.Key}: {kv.Value}"));

            return $"Toplam: {TotalFiles} görüntü ({SuccessCount} başarılı, {ErrorCount} hatalı)  |  "
                 + $"Ortalama Güven: %{AverageConfidencePercent:0.0}  |  Süre: {TotalInferenceMs} ms  |  Dağılım: [{dist}]";
        }
    }
}

public static class BatchStatisticsCalculator
{
    public static BatchSummaryReport Summarize(IReadOnlyList<PredictionResult> results)
    {
        if (results is null || results.Count == 0)
        {
            return new BatchSummaryReport(0, 0, 0, 0.0, 0L, new Dictionary<string, int>());
        }

        List<PredictionResult> succeeded = results.Where(r => r.IsSuccess).ToList();
        int errorCount = results.Count - succeeded.Count;
        double avgConf = succeeded.Count > 0
            ? Math.Round(succeeded.Average(r => r.ConfidencePercentage), 2)
            : 0.0;
        long totalMs = succeeded.Sum(r => r.InferenceTimeMs);

        Dictionary<string, int> dist = succeeded
            .GroupBy(r => r.PredictedKey, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(g => g.Count())
            .ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);

        return new BatchSummaryReport(
            TotalFiles: results.Count,
            SuccessCount: succeeded.Count,
            ErrorCount: errorCount,
            AverageConfidencePercent: avgConf,
            TotalInferenceMs: totalMs,
            CategoryDistribution: dist);
    }
}
