namespace ImageClassifierApp.Models;

/// <summary>
/// ML.NET görüntü sınıflandırma modelinin eğitim ve değerlendirme metriklerini içerir.
/// </summary>
public sealed class ModelTrainingReport
{
    public DateTime TrainedAt { get; init; } = DateTime.Now;
    public string DatasetPath { get; init; } = string.Empty;
    public string ModelFilePath { get; init; } = string.Empty;
    public int TotalImages { get; init; }
    public int CategoryCount { get; init; }
    public IReadOnlyList<string> Categories { get; init; } = Array.Empty<string>();
    public IReadOnlyDictionary<string, int> ImagesPerCategory { get; init; } = new Dictionary<string, int>();
    public double MicroAccuracy { get; init; }
    public double MacroAccuracy { get; init; }
    public double LogLoss { get; init; }
    public double DurationSeconds { get; init; }
    public double ModelFileSizeKb { get; init; }
    public string ExecutionEnvironment { get; init; } = "CPU (x64 · Microsoft.ML LBFGS Multiclass)";
}
