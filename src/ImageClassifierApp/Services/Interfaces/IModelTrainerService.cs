using ImageClassifierApp.Models;

namespace ImageClassifierApp.Services.Interfaces;

/// <summary>
/// Etiketli görüntü veri seti üzerinden ML.NET sınıflandırma modeli eğiten servis sözleşmesi.
/// </summary>
public interface IModelTrainerService
{
    Task<ModelTrainingReport> TrainAndSaveModelAsync(
        string datasetDirectory,
        string outputModelPath,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default);
}
