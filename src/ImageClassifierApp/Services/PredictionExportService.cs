using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using ImageClassifierApp.Models;
using ImageClassifierApp.Services.Interfaces;

namespace ImageClassifierApp.Services;

/// <summary>
/// Tekli tahmin geçmişini veya toplu klasör tahmin sonuçlarını CSV, JSON ve TXT olarak dışa aktarır.
/// </summary>
public sealed class PredictionExportService : IPredictionExportService
{
    public string SaveDialogFilter =>
        "CSV Tablosu (*.csv)|*.csv|JSON Veri Dosyası (*.json)|*.json|Metin Raporu (*.txt)|*.txt";

    public void ExportResults(IEnumerable<PredictionResult> results, string destinationFilePath)
    {
        if (string.IsNullOrWhiteSpace(destinationFilePath))
        {
            throw new ArgumentException("Hedef kayıt dosya yolu boş olamaz.", nameof(destinationFilePath));
        }

        List<PredictionResult> list = results?.ToList() ?? [];
        if (list.Count == 0)
        {
            throw new InvalidOperationException("Dışa aktarılacak herhangi bir tahmin sonucu bulunmuyor.");
        }

        string? directory = Path.GetDirectoryName(Path.GetFullPath(destinationFilePath));
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string ext = Path.GetExtension(destinationFilePath).ToLowerInvariant();
        switch (ext)
        {
            case ".json":
                ExportJson(list, destinationFilePath);
                break;
            case ".txt":
                ExportTxt(list, destinationFilePath);
                break;
            default:
                ExportCsv(list, destinationFilePath);
                break;
        }
    }

    private static void ExportCsv(IReadOnlyList<PredictionResult> list, string filePath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("TarihSaat;DosyaAdi;TahminEdilenSinif;GuvenYuzdesi;Cozunurluk;BoyutKB;SureMs;Durum;TumSinifSkorlari;TamYol");

        foreach (PredictionResult item in list)
        {
            string status = item.IsSuccess ? "Basarili" : $"Hata ({item.ErrorMessage})";
            string conf = item.IsSuccess
                ? item.ConfidencePercentage.ToString("0.00", CultureInfo.InvariantCulture)
                : "0.00";

            sb.AppendLine(string.Join(";",
                EscapeCsv(item.Timestamp.ToString("yyyy-MM-dd HH:mm:ss")),
                EscapeCsv(item.FileName),
                EscapeCsv(item.PredictedKey),
                EscapeCsv(conf),
                EscapeCsv(item.Dimensions),
                EscapeCsv(item.FileSizeKb.ToString("0.0", CultureInfo.InvariantCulture)),
                EscapeCsv(item.InferenceTimeMs.ToString(CultureInfo.InvariantCulture)),
                EscapeCsv(status),
                EscapeCsv(item.AllScoresSummary),
                EscapeCsv(item.ImagePath)));
        }

        // UTF-8 BOM ile Excel'de Türkçe karakterlerin düzgün açılmasını sağla
        File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private static void ExportJson(IReadOnlyList<PredictionResult> list, string filePath)
    {
        BatchSummaryReport summary = BatchStatisticsCalculator.Summarize(list);

        var payload = new
        {
            GeneratedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            Application = "YMH219 - ML.NET Image Classifier",
            Summary = new
            {
                summary.TotalFiles,
                summary.SuccessCount,
                summary.ErrorCount,
                summary.AverageConfidencePercent,
                summary.TotalInferenceMs,
                summary.CategoryDistribution
            },
            Predictions = list.Select(r => new
            {
                Timestamp = r.Timestamp.ToString("yyyy-MM-dd HH:mm:ss"),
                r.FileName,
                r.ImagePath,
                r.Dimensions,
                r.FileSizeKb,
                r.IsSuccess,
                r.PredictedKey,
                r.PredictedDisplayName,
                r.ConfidencePercentage,
                r.InferenceTimeMs,
                r.ErrorMessage,
                Scores = r.AllClassScores.Select(s => new
                {
                    s.Rank,
                    s.CategoryKey,
                    s.Percentage
                })
            })
        };

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        string json = JsonSerializer.Serialize(payload, options);
        File.WriteAllText(filePath, json, Encoding.UTF8);
    }

    private static void ExportTxt(IReadOnlyList<PredictionResult> list, string filePath)
    {
        BatchSummaryReport summary = BatchStatisticsCalculator.Summarize(list);
        var sb = new StringBuilder();

        sb.AppendLine("========================================================================");
        sb.AppendLine("         YMH 219 — ML.NET GÖRÜNTÜ SINIFLANDIRMA TAHMİN RAPORU");
        sb.AppendLine("========================================================================");
        sb.AppendLine($"Oluşturulma Tarihi : {DateTime.Now:dd.MM.yyyy HH:mm:ss}");
        sb.AppendLine($"Özet İstatistik    : {summary.FormattedSummaryText}");
        sb.AppendLine("------------------------------------------------------------------------");
        sb.AppendLine();

        int index = 1;
        foreach (PredictionResult r in list)
        {
            sb.AppendLine($"[{index:D2}] Dosya      : {r.FileName} ({r.Dimensions}, {r.FileSizeKb:0.0} KB)");
            sb.AppendLine($"     Tam Yol    : {r.ImagePath}");
            if (r.IsSuccess)
            {
                sb.AppendLine($"     Tahmin     : {r.PredictedDisplayName} ({r.PredictedKey})");
                sb.AppendLine($"     Güven Skoru: {r.FormattedConfidence} ({r.InferenceTimeMs} ms)");
                sb.AppendLine($"     Tüm Skorlar: {r.AllScoresSummary}");
            }
            else
            {
                sb.AppendLine($"     Durum      : HATA — {r.ErrorMessage}");
            }
            sb.AppendLine();
            index++;
        }

        File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
    }

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        if (value.Contains(';') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
        {
            return $"\"{value.Replace("\"", "\"\"")}\"";
        }

        return value;
    }
}
