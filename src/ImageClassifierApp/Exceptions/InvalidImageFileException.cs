namespace ImageClassifierApp.Exceptions;

/// <summary>
/// Seçilen görüntü dosyası mevcut olmadığında, desteklenmeyen uzantıya sahip olduğunda
/// veya bozuk bayt içeriği nedeniyle okunamadığında fırlatılır.
/// </summary>
public sealed class InvalidImageFileException : Exception
{
    public string FilePath { get; }

    public InvalidImageFileException(string message, string filePath, Exception? innerException = null)
        : base(message, innerException)
    {
        FilePath = filePath;
    }
}
