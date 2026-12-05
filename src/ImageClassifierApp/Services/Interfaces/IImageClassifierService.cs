using ImageClassifierApp.Models;

namespace ImageClassifierApp.Services.Interfaces;

/// <summary>
/// Eğitilmiş ML.NET modelini yükleyip tekli ve toplu görüntü tahmini yürüten servis sözleşmesi.
/// </summary>
public interface IImageClassifierService : IDisposable
{
    bool IsModelLoaded { get; }
    string? LoadedModelPath { get; }
    IReadOnlyList<string> KnownLabels { get; }

    void LoadModel(string modelFilePath);
    PredictionResult PredictSingleImage(string imageFilePath);

    Task<IReadOnlyList<PredictionResult>> PredictDirectoryAsync(
        string directoryPath,
        bool includeSubdirectories = false,
        IProgress<(int current, int total, string fileName)>? progress = null,
        CancellationToken cancellationToken = default);
}
