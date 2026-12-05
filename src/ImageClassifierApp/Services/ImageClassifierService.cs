using System.Diagnostics;
using ImageClassifierApp.Exceptions;
using ImageClassifierApp.Models;
using ImageClassifierApp.Services.Interfaces;
using Microsoft.ML;
using Microsoft.ML.Data;

namespace ImageClassifierApp.Services;

/// <summary>
/// Eğitilmiş ML.NET (.zip) modelini belleğe yükler, PredictionEngine üzerinden tahmin alır
/// ve çıktı şemasındaki SlotNames meta verisini kullanarak tüm sınıfların olasılıklarını eşleştirir.
/// </summary>
public partial class ImageClassifierService : IImageClassifierService
{
    private readonly MLContext _mlContext = new(seed: 42);
    private readonly object _syncLock = new();

    private ITransformer? _loadedModel;
    private PredictionEngine<ImageInputData, ImagePredictionSchema>? _predictionEngine;
    private string[] _knownLabels = Array.Empty<string>();
    private bool _disposed;

    public bool IsModelLoaded
    {
        get
        {
            lock (_syncLock)
            {
                return _predictionEngine is not null;
            }
        }
    }

    public string? LoadedModelPath { get; private set; }

    public IReadOnlyList<string> KnownLabels => _knownLabels;

    public void LoadModel(string modelFilePath)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (string.IsNullOrWhiteSpace(modelFilePath) || !File.Exists(modelFilePath))
        {
            throw new ModelNotReadyException(
                $"Eğitilmiş ML.NET model dosyası bulunamadı:\n{modelFilePath}\n\nLütfen 'Model Eğitimi' sekmesinden modeli eğitin veya geçerli bir .zip model dosyası seçin.",
                modelFilePath);
        }

        string fullPath = Path.GetFullPath(modelFilePath);
        var fileInfo = new FileInfo(fullPath);
        if (fileInfo.Length < 128)
        {
            throw new ModelNotReadyException(
                $"Model dosyası geçersiz veya bozuk görünüyor ({fileInfo.Length} bayt):\n{fullPath}",
                fullPath);
        }

        try
        {
            ITransformer model = _mlContext.Model.Load(fullPath, out _);
            PredictionEngine<ImageInputData, ImagePredictionSchema> engine =
                _mlContext.Model.CreatePredictionEngine<ImageInputData, ImagePredictionSchema>(model);

            string[] extractedLabels = ExtractSlotNames(engine.OutputSchema);

            lock (_syncLock)
            {
                _predictionEngine?.Dispose();
                _loadedModel = model;
                _predictionEngine = engine;
                _knownLabels = extractedLabels;
                LoadedModelPath = fullPath;
            }
        }
        catch (Exception ex) when (ex is not ModelNotReadyException)
        {
            throw new ModelNotReadyException(
                $"ML.NET model dosyası yüklenirken hata oluştu. Dosya bozuk veya uyumsuz bir şemaya sahip olabilir:\n{Path.GetFileName(fullPath)}",
                fullPath,
                ex);
        }
    }

    public PredictionResult PredictSingleImage(string imageFilePath)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        if (!IsModelLoaded)
        {
            throw new ModelNotReadyException(
                "Tahmin yapabilmek için önce eğitilmiş bir ML.NET modeli yüklenmelidir.",
                LoadedModelPath);
        }

        // Görüntü dosyasının varlığını ve bütünlüğünü doğrula
        int width;
        int height;
        long sizeBytes;
        using (Bitmap validatedBmp = ImageFileValidator.LoadValidatedBitmap(imageFilePath, out sizeBytes))
        {
            width = validatedBmp.Width;
            height = validatedBmp.Height;
        }

        string fullImagePath = Path.GetFullPath(imageFilePath);
        var sw = Stopwatch.StartNew();

        ImagePredictionSchema rawPrediction;
        string[] labelsSnapshot;

        lock (_syncLock)
        {
            if (_predictionEngine is null)
            {
                throw new ModelNotReadyException("Tahmin motoru hazır değil.", LoadedModelPath);
            }

            rawPrediction = _predictionEngine.Predict(new ImageInputData
            {
                ImagePath = fullImagePath
            });
            labelsSnapshot = _knownLabels;
        }

        sw.Stop();

        float[] probabilities = NormalizeProbabilities(rawPrediction.Score);
        List<ClassScoreItem> allScores = BuildSortedClassScores(probabilities, labelsSnapshot);

        string topKey = !string.IsNullOrWhiteSpace(rawPrediction.PredictedLabel)
            ? rawPrediction.PredictedLabel
            : (allScores.FirstOrDefault()?.CategoryKey ?? "Bilinmiyor");

        float topProb = allScores.FirstOrDefault(s =>
            string.Equals(s.CategoryKey, topKey, StringComparison.OrdinalIgnoreCase))?.Probability
            ?? (allScores.FirstOrDefault()?.Probability ?? 0f);

        CategoryMetadata meta = CategoryMetadata.Resolve(topKey);

        return new PredictionResult
        {
            Timestamp = DateTime.Now,
            ImagePath = fullImagePath,
            FileSizeKb = Math.Round(sizeBytes / 1024.0, 1),
            ImageWidth = width,
            ImageHeight = height,
            IsSuccess = true,
            PredictedKey = topKey,
            PredictedDisplayName = meta.DisplayName,
            CategoryDescription = meta.Description,
            TopProbability = topProb,
            InferenceTimeMs = Math.Max(1, sw.ElapsedMilliseconds),
            AllClassScores = allScores
        };
    }

    private static string[] ExtractSlotNames(DataViewSchema outputSchema)
    {
        DataViewSchema.Column? scoreCol = outputSchema.GetColumnOrNull("Score");
        if (scoreCol is null)
        {
            return Array.Empty<string>();
        }

        var slotNames = default(VBuffer<ReadOnlyMemory<char>>);
        if (!scoreCol.Value.HasSlotNames())
        {
            return Array.Empty<string>();
        }

        scoreCol.Value.GetSlotNames(ref slotNames);
        return slotNames.DenseValues()
            .Select(v => v.ToString())
            .ToArray();
    }

    private static float[] NormalizeProbabilities(float[] rawScores)
    {
        if (rawScores is null || rawScores.Length == 0)
        {
            return Array.Empty<float>();
        }

        float sum = rawScores.Sum();
        bool allNonNegative = rawScores.All(v => v >= 0f && !float.IsNaN(v) && !float.IsInfinity(v));

        if (allNonNegative && sum > 0.98f && sum < 1.02f)
        {
            return rawScores;
        }

        if (allNonNegative && sum > 0f)
        {
            return rawScores.Select(v => v / sum).ToArray();
        }

        // Softmax geri dönüşü
        float max = rawScores.Max();
        double[] exp = rawScores.Select(v => Math.Exp(v - max)).ToArray();
        double expSum = exp.Sum();
        return exp.Select(v => (float)(v / expSum)).ToArray();
    }

    private static List<ClassScoreItem> BuildSortedClassScores(float[] probabilities, string[] labels)
    {
        var items = new List<(string key, float prob)>(probabilities.Length);
        for (int i = 0; i < probabilities.Length; i++)
        {
            string key = i < labels.Length && !string.IsNullOrWhiteSpace(labels[i])
                ? labels[i]
                : $"Sinif_{i + 1}";
            items.Add((key, probabilities[i]));
        }

        return items
            .OrderByDescending(x => x.prob)
            .Select((item, idx) =>
            {
                CategoryMetadata meta = CategoryMetadata.Resolve(item.key);
                return new ClassScoreItem
                {
                    Rank = idx + 1,
                    CategoryKey = item.key,
                    DisplayName = meta.DisplayName,
                    Probability = item.prob
                };
            })
            .ToList();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        lock (_syncLock)
        {
            _predictionEngine?.Dispose();
            _predictionEngine = null;
            _loadedModel = null;
            _disposed = true;
        }
    }
}
