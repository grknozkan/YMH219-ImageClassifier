using System.Drawing.Imaging;
using ImageClassifierApp.Forms;
using ImageClassifierApp.Models;
using ImageClassifierApp.Services;

namespace ImageClassifierApp;

/// <summary>
/// Komut satırından (--prepare-assets) çağrıldığında 5 kategorili veri setini oluşturur,
/// ML.NET modelini eğitip kaydeder ve README dokümantasyonu için arayüz ekran görüntülerini üretir.
/// </summary>
internal static class AssetBootstrapper
{
    public static int RunHeadlessBootstrap()
    {
        try
        {
            Console.WriteLine("[1/4] 5 kategorili veri seti ve test görüntüleri oluşturuluyor...");
            SampleDatasetGenerator.EnsureDatasetAndSamples(
                ProjectPaths.DatasetDirectory,
                ProjectPaths.SamplesDirectory,
                imagesPerCategory: 32,
                forceRegenerate: true);

            Console.WriteLine("[2/4] ML.NET modeli eğitiliyor ve models/image_classifier_model.zip kaydediliyor...");
            var trainer = new ModelTrainerService();
            ModelTrainingReport report = trainer.TrainAndSaveModelAsync(
                ProjectPaths.DatasetDirectory,
                ProjectPaths.DefaultModelFilePath,
                new Progress<string>(Console.WriteLine)).GetAwaiter().GetResult();

            Console.WriteLine($"      Mikro Doğruluk: %{report.MicroAccuracy * 100:0.00} | Makro Doğruluk: %{report.MacroAccuracy * 100:0.00} | Süre: {report.DurationSeconds:0.00} sn");

            Console.WriteLine("[3/4] Bağımsız test örnekleri (samples/) doğrulanıyor...");
            using (var verifier = new ImageClassifierService())
            {
                verifier.LoadModel(ProjectPaths.DefaultModelFilePath);
                IReadOnlyList<PredictionResult> sampleCheck = verifier
                    .PredictDirectoryAsync(ProjectPaths.SamplesDirectory)
                    .GetAwaiter()
                    .GetResult();

                foreach (PredictionResult r in sampleCheck)
                {
                    Console.WriteLine($"      {r.FileName,-32} -> {r.PredictedKey,-12} ({r.FormattedConfidence})");
                }
            }

            Console.WriteLine("[4/4] Uygulama ekran görüntüleri screenshots/ klasörüne kaydediliyor...");
            Directory.CreateDirectory(ProjectPaths.ScreenshotsDirectory);
            CaptureFormScreenshots(report);

            Console.WriteLine("[TAMAMLANDI] Tüm varlıklar başarıyla hazırlandı.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[HATA] Bootstrap başarısız: {ex}");
            return 1;
        }
    }

    private static void CaptureFormScreenshots(ModelTrainingReport report)
    {
        using var form = new MainForm();
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-2000, -2000);
        form.Show();
        Application.DoEvents();

        form.TryLoadModel(ProjectPaths.DefaultModelFilePath, showPopupOnError: false);

        // 1. Ekran Görüntüsü: Tekli Görüntü Sınıflandırma (Gün Batımı veya Deniz örneği)
        string[] samples = Directory.GetFiles(ProjectPaths.SamplesDirectory, "*.jpg")
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (samples.Length > 0)
        {
            // Önce birkaç örnek çalıştır ki geçmiş sayacı da dolsun
            foreach (string s in samples.Take(4))
            {
                form.ClassifyAndDisplaySingleImage(s, showErrorDialog: false);
            }

            string featuredSample = samples.FirstOrDefault(s => s.Contains("gunbatimi", StringComparison.OrdinalIgnoreCase))
                                 ?? samples[0];
            form.SelectTabIndex(0);
            form.ClassifyAndDisplaySingleImage(featuredSample, showErrorDialog: false);
            Application.DoEvents();
            SaveControlBitmap(form, Path.Combine(ProjectPaths.ScreenshotsDirectory, "01_single_prediction.png"));
        }

        // 2. Ekran Görüntüsü: Toplu Klasör Tahmini (Batch)
        form.SelectTabIndex(1);
        Application.DoEvents();
        form.RunBatchPredictionAsync(ProjectPaths.SamplesDirectory, showDialogs: false).GetAwaiter().GetResult();
        Application.DoEvents();
        SaveControlBitmap(form, Path.Combine(ProjectPaths.ScreenshotsDirectory, "02_batch_prediction.png"));

        // 3. Ekran Görüntüsü: Model Eğitimi & Proje Bilgisi
        form.SelectTabIndex(2);
        Application.DoEvents();
        form.TrainModelFromUiAsync(ProjectPaths.DatasetDirectory, ProjectPaths.DefaultModelFilePath, showDialogOnFinish: false)
            .GetAwaiter()
            .GetResult();
        Application.DoEvents();
        SaveControlBitmap(form, Path.Combine(ProjectPaths.ScreenshotsDirectory, "03_model_training_and_info.png"));

        form.Close();
    }

    private static void SaveControlBitmap(Form form, string targetPath)
    {
        form.Refresh();
        Application.DoEvents();
        using var bmp = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
        bmp.Save(targetPath, ImageFormat.Png);
    }
}
