using System.Runtime.InteropServices;
using ImageClassifierApp.Exceptions;

namespace ImageClassifierApp.Services;

/// <summary>
/// Görüntü dosyalarının varlığını, uzantısını, boyutunu ve GDI+ / ML.NET uyumluluğunu doğrular.
/// </summary>
public static class ImageFileValidator
{
    public static readonly string[] SupportedExtensions = [".jpg", ".jpeg", ".png", ".bmp", ".gif"];

    public static string FileDialogFilter =>
        "Görüntü Dosyaları (*.jpg;*.jpeg;*.png;*.bmp;*.gif)|*.jpg;*.jpeg;*.png;*.bmp;*.gif|Tüm Dosyalar (*.*)|*.*";

    public static bool HasSupportedExtension(string filePath)
    {
        string ext = Path.GetExtension(filePath);
        return SupportedExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Dosyayı kilitlemeden (MemoryStream üzerinden) açarak geçerli bir görüntü olup olmadığını doğrular
    /// ve klonlanmış güvenli bir <see cref="Bitmap"/> örneği döndürür.
    /// </summary>
    public static Bitmap LoadValidatedBitmap(string filePath, out long fileSizeBytes)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new InvalidImageFileException("Görüntü dosya yolu boş olamaz.", string.Empty);
        }

        if (!File.Exists(filePath))
        {
            throw new InvalidImageFileException(
                $"Seçilen görüntü dosyası bulunamadı:\n{filePath}",
                filePath);
        }

        if (!HasSupportedExtension(filePath))
        {
            string ext = Path.GetExtension(filePath);
            throw new InvalidImageFileException(
                $"Desteklenmeyen dosya uzantısı ('{ext}'). Lütfen JPG, PNG, BMP veya GIF formatında bir görüntü seçin.",
                filePath);
        }

        var info = new FileInfo(filePath);
        fileSizeBytes = info.Length;
        if (fileSizeBytes == 0)
        {
            throw new InvalidImageFileException(
                "Seçilen görüntü dosyası boş (0 bayt).",
                filePath);
        }

        try
        {
            byte[] rawBytes = File.ReadAllBytes(filePath);
            using var ms = new MemoryStream(rawBytes);
            using var tempImage = Image.FromStream(ms, useEmbeddedColorManagement: false, validateImageData: true);
            return new Bitmap(tempImage);
        }
        catch (Exception ex) when (ex is ArgumentException or OutOfMemoryException or ExternalException or IOException)
        {
            throw new InvalidImageFileException(
                $"Dosya geçerli bir görüntü olarak okunamadı veya bozuk:\n{Path.GetFileName(filePath)}",
                filePath,
                ex);
        }
    }
}
