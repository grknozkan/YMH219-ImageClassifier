namespace ImageClassifierApp.Exceptions;

/// <summary>
/// Eğitilmiş ML.NET model dosyası bulunamadığında, bozuk olduğunda veya henüz yüklenmediğinde fırlatılır.
/// </summary>
public sealed class ModelNotReadyException : Exception
{
    public string? ModelPath { get; }

    public ModelNotReadyException(string message, string? modelPath = null, Exception? innerException = null)
        : base(message, innerException)
    {
        ModelPath = modelPath;
    }
}
