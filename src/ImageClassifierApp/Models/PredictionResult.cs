namespace ImageClassifierApp.Models;

/// <summary>
/// Tekli veya toplu görüntü sınıflandırma işleminin ayrıntılı sonucunu taşır.
/// </summary>
public sealed class PredictionResult
{
    public DateTime Timestamp { get; init; } = DateTime.Now;
    public string ImagePath { get; init; } = string.Empty;
    public string FileName => Path.GetFileName(ImagePath);
    public double FileSizeKb { get; init; }
    public int ImageWidth { get; init; }
    public int ImageHeight { get; init; }
    public string Dimensions => ImageWidth > 0 && ImageHeight > 0 ? $"{ImageWidth}x{ImageHeight}" : "-";
    public bool IsSuccess { get; init; }
    public string PredictedKey { get; init; } = string.Empty;
    public string PredictedDisplayName { get; init; } = string.Empty;
    public string CategoryDescription { get; init; } = string.Empty;
    public float TopProbability { get; init; }
    public double ConfidencePercentage => Math.Round(TopProbability * 100.0, 2);
    public string FormattedConfidence => IsSuccess ? $"%{ConfidencePercentage:0.00}" : "-";
    public long InferenceTimeMs { get; init; }
    public IReadOnlyList<ClassScoreItem> AllClassScores { get; init; } = Array.Empty<ClassScoreItem>();
    public string? ErrorMessage { get; init; }

    public string AllScoresSummary =>
        AllClassScores.Count == 0
            ? "-"
            : string.Join(" | ", AllClassScores.Select(s => $"{s.CategoryKey}: %{s.Percentage:0.0}"));

    public static PredictionResult Failure(string imagePath, string errorMessage) =>
        new()
        {
            Timestamp = DateTime.Now,
            ImagePath = imagePath,
            IsSuccess = false,
            PredictedKey = "HATA",
            PredictedDisplayName = "⚠️ İşlenemedi",
            ErrorMessage = errorMessage
        };
}
