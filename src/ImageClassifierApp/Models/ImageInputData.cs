using Microsoft.ML.Data;

namespace ImageClassifierApp.Models;

/// <summary>
/// ML.NET eğitim ve tahmin hattına (pipeline) gönderilen görüntü girdi şeması.
/// </summary>
public sealed class ImageInputData
{
    [LoadColumn(0)]
    public string ImagePath { get; set; } = string.Empty;

    [LoadColumn(1)]
    public string Label { get; set; } = string.Empty;
}
