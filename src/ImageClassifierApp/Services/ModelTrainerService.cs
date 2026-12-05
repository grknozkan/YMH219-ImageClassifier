using System.Diagnostics;
using System.Runtime.InteropServices;
using ImageClassifierApp.Exceptions;
using ImageClassifierApp.Models;
using ImageClassifierApp.Services.Interfaces;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms.Image;

namespace ImageClassifierApp.Services;

/// <summary>
/// Etiketli klasör yapısındaki görüntülerden (dataset/&lt;Kategori&gt;/*.jpg)
/// ML.NET görüntü ön-işleme ve çok sınıflı L-BFGS Maximum Entropy modeli eğitir.
/// </summary>
public sealed class ModelTrainerService : IModelTrainerService
{
    private const int FeatureImageWidth = 64;
    private const int FeatureImageHeight = 64;

    public Task<ModelTrainingReport> TrainAndSaveModelAsync(
        string datasetDirectory,
        string outputModelPath,
        IProgress<string>? progress = null,
        CancellationToken cancellationToken = default)
    {
        return Task.Run(() => TrainInternal(datasetDirectory, outputModelPath, progress, cancellationToken), cancellationToken);
    }

    private static ModelTrainingReport TrainInternal(
        string datasetDirectory,
        string outputModelPath,
        IProgress<string>? progress,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(datasetDirectory) || !Directory.Exists(datasetDirectory))
        {
            throw new DatasetValidationException(
                $"Veri seti klasörü bulunamadı:\n{datasetDirectory}",
                datasetDirectory ?? string.Empty);
        }

        progress?.Report("Veri seti klasörleri taranıyor ve doğrulanıyor...");
        cancellationToken.ThrowIfCancellationRequested();

        var categoryDirs = Directory.GetDirectories(datasetDirectory)
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var trainSamples = new List<ImageInputData>();
        var testSamples = new List<ImageInputData>();
        var allSamples = new List<ImageInputData>();
        var perCategoryCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var rng = new Random(42);

        foreach (string dir in categoryDirs)
        {
            string label = Path.GetFileName(dir);
            List<string> files = Directory.EnumerateFiles(dir)
                .Where(ImageFileValidator.HasSupportedExtension)
                .Select(Path.GetFullPath)
                .OrderBy(_ => rng.Next())
                .ToList();

            if (files.Count >= 2)
            {
                perCategoryCounts[label] = files.Count;
                int holdoutCount = Math.Max(1, (int)Math.Round(files.Count * 0.2));

                for (int i = 0; i < files.Count; i++)
                {
                    var sample = new ImageInputData { ImagePath = files[i], Label = label };
                    allSamples.Add(sample);
                    if (i < holdoutCount)
                    {
                        testSamples.Add(sample);
                    }
                    else
                    {
                        trainSamples.Add(sample);
                    }
                }
            }
        }

        if (perCategoryCounts.Count < 2)
        {
            throw new DatasetValidationException(
                "ML.NET model eğitimi için veri seti klasöründe en az 2 farklı kategori alt klasörü (ve her birinde en az 2 görüntü) bulunmalıdır.",
                datasetDirectory);
        }

        // Örnekleri deterministik biçimde karıştır
        trainSamples = trainSamples.OrderBy(_ => rng.Next()).ToList();
        allSamples = allSamples.OrderBy(_ => rng.Next()).ToList();

        var sw = Stopwatch.StartNew();
        var mlContext = new MLContext(seed: 42);

        progress?.Report($"{perCategoryCounts.Count} kategori, toplam {allSamples.Count} görüntü yüklendi. ML.NET hattı kuruluyor...");
        cancellationToken.ThrowIfCancellationRequested();

        var pipeline = BuildPipeline(mlContext);

        // 1. Aşama: Katmanlı %80 eğitim / %20 doğrulama ayrımı ile gerçek doğruluk metriklerini ölç
        progress?.Report("Doğrulama metrikleri hesaplanıyor (%80 eğitim / %20 test ayrımı)...");
        IDataView trainDataView = mlContext.Data.LoadFromEnumerable(trainSamples);
        IDataView testDataView = mlContext.Data.LoadFromEnumerable(testSamples);

        ITransformer evalModel = pipeline.Fit(trainDataView);
        IDataView predictions = evalModel.Transform(testDataView);
        MulticlassClassificationMetrics metrics = mlContext.MulticlassClassification.Evaluate(
            predictions,
            labelColumnName: "LabelKey",
            scoreColumnName: "Score",
            predictedLabelColumnName: "PredictedLabel");

        cancellationToken.ThrowIfCancellationRequested();

        // 2. Aşama: Nihai modeli tüm etiketli veriyle eğit ve .zip olarak kaydet
        progress?.Report("Nihai ML.NET modeli tüm veri setiyle eğitiliyor ve kaydediliyor...");
        IDataView fullDataView = mlContext.Data.LoadFromEnumerable(allSamples);
        ITransformer finalModel = pipeline.Fit(fullDataView);

        string fullModelPath = Path.GetFullPath(outputModelPath);
        string? modelDir = Path.GetDirectoryName(fullModelPath);
        if (!string.IsNullOrWhiteSpace(modelDir))
        {
            Directory.CreateDirectory(modelDir);
        }

        mlContext.Model.Save(finalModel, fullDataView.Schema, fullModelPath);
        sw.Stop();

        double modelSizeKb = Math.Round(new FileInfo(fullModelPath).Length / 1024.0, 1);
        progress?.Report($"Model eğitimi tamamlandı! Mikro Doğruluk: %{metrics.MicroAccuracy * 100:0.0}");

        return new ModelTrainingReport
        {
            TrainedAt = DateTime.Now,
            DatasetPath = Path.GetFullPath(datasetDirectory),
            ModelFilePath = fullModelPath,
            TotalImages = allSamples.Count,
            CategoryCount = perCategoryCounts.Count,
            Categories = perCategoryCounts.Keys.ToList(),
            ImagesPerCategory = perCategoryCounts,
            MicroAccuracy = metrics.MicroAccuracy,
            MacroAccuracy = metrics.MacroAccuracy,
            LogLoss = metrics.LogLoss,
            DurationSeconds = Math.Round(sw.Elapsed.TotalSeconds, 2),
            ModelFileSizeKb = modelSizeKb,
            ExecutionEnvironment = $"CPU ({RuntimeInformation.ProcessArchitecture} · {Environment.ProcessorCount} Çekirdek · ML.NET 4.0 L-BFGS)"
        };
    }

    private static IEstimator<ITransformer> BuildPipeline(MLContext mlContext)
    {
        return mlContext.Transforms.Conversion
            .MapValueToKey(
                outputColumnName: "LabelKey",
                inputColumnName: nameof(ImageInputData.Label))
            .Append(mlContext.Transforms.LoadImages(
                outputColumnName: "ImageObject",
                imageFolder: string.Empty,
                inputColumnName: nameof(ImageInputData.ImagePath)))
            .Append(mlContext.Transforms.ResizeImages(
                outputColumnName: "ResizedImage",
                imageWidth: FeatureImageWidth,
                imageHeight: FeatureImageHeight,
                inputColumnName: "ImageObject",
                resizing: ImageResizingEstimator.ResizingKind.Fill))
            .Append(mlContext.Transforms.ExtractPixels(
                outputColumnName: "Features",
                inputColumnName: "ResizedImage",
                interleavePixelColors: true,
                offsetImage: 117f,
                scaleImage: 1f / 128f))
            .AppendCacheCheckpoint(mlContext)
            .Append(mlContext.MulticlassClassification.Trainers.LbfgsMaximumEntropy(
                labelColumnName: "LabelKey",
                featureColumnName: "Features"))
            .Append(mlContext.Transforms.Conversion.MapKeyToValue(
                outputColumnName: "PredictedLabel",
                inputColumnName: "PredictedLabel"));
    }
}
