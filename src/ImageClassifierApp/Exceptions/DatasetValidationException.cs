namespace ImageClassifierApp.Exceptions;

/// <summary>
/// Eğitim veri seti klasörü geçersiz olduğunda veya en az iki kategori içermediğinde fırlatılır.
/// </summary>
public sealed class DatasetValidationException : Exception
{
    public string DatasetDirectory { get; }

    public DatasetValidationException(string message, string datasetDirectory)
        : base(message)
    {
        DatasetDirectory = datasetDirectory;
    }
}
