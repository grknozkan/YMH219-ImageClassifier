using Microsoft.ML.Data;

namespace ImageClassifierApp.Models;

/// <summary>
/// ML.NET çok sınıflı görüntü sınıflandırma modelinin ham çıktı şeması.
/// </summary>
public sealed class ImagePredictionSchema
{
    [ColumnName("PredictedLabel")]
    public string PredictedLabel { get; set; } = string.Empty;

    [ColumnName("Score")]
    public float[] Score { get; set; } = Array.Empty<float>();
}
