using ImageClassifierApp.Models;

namespace ImageClassifierApp.Services.Interfaces;

/// <summary>
/// Sınıflandırma sonuçlarını CSV, JSON ve TXT formatlarında dışa aktaran servis sözleşmesi.
/// </summary>
public interface IPredictionExportService
{
    string SaveDialogFilter { get; }
    void ExportResults(IEnumerable<PredictionResult> results, string destinationFilePath);
}
