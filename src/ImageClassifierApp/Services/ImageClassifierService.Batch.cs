using ImageClassifierApp.Exceptions;
using ImageClassifierApp.Models;

namespace ImageClassifierApp.Services;

public partial class ImageClassifierService
{
    public Task<IReadOnlyList<PredictionResult>> PredictDirectoryAsync(
        string directoryPath,
        bool includeSubdirectories = false,
        IProgress<(int current, int total, string fileName)>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (!IsModelLoaded)
        {
            throw new ModelNotReadyException(
                "Toplu klasör tahmini başlatılmadan önce ML.NET modeli yüklenmelidir.",
                LoadedModelPath);
        }

        if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
        {
            throw new DirectoryNotFoundException($"Seçilen klasör bulunamadı:\n{directoryPath}");
        }

        return Task.Run<IReadOnlyList<PredictionResult>>(() =>
        {
            SearchOption option = includeSubdirectories
                ? SearchOption.AllDirectories
                : SearchOption.TopDirectoryOnly;

            List<string> imageFiles = Directory.EnumerateFiles(directoryPath, "*.*", option)
                .Where(ImageFileValidator.HasSupportedExtension)
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var results = new List<PredictionResult>(imageFiles.Count);
            int total = imageFiles.Count;

            for (int i = 0; i < total; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                string file = imageFiles[i];
                progress?.Report((i + 1, total, Path.GetFileName(file)));

                try
                {
                    PredictionResult single = PredictSingleImage(file);
                    results.Add(single);
                }
                catch (InvalidImageFileException imgEx)
                {
                    results.Add(PredictionResult.Failure(file, imgEx.Message));
                }
                catch (Exception ex)
                {
                    results.Add(PredictionResult.Failure(file, $"Tahmin hatası: {ex.Message}"));
                }
            }

            return results;
        }, cancellationToken);
    }
}
