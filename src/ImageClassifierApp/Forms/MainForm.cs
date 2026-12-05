using ImageClassifierApp.Exceptions;
using ImageClassifierApp.Models;
using ImageClassifierApp.Services;
using ImageClassifierApp.Services.Interfaces;
using ImageClassifierApp.UI;

namespace ImageClassifierApp.Forms;

/// <summary>
/// ML.NET Görüntü Sınıflandırma uygulamasının ana penceresi.
/// Servis katmanını (IImageClassifierService, IModelTrainerService, IPredictionExportService)
/// olay güdümlü Windows Forms arayüzü ile birleştirir.
/// </summary>
public partial class MainForm : Form
{
    private readonly IImageClassifierService _classifierService;
    private readonly IModelTrainerService _trainerService;
    private readonly IPredictionExportService _exportService;

    private readonly List<PredictionResult> _sessionHistory = [];
    private IReadOnlyList<PredictionResult> _batchResults = Array.Empty<PredictionResult>();
    private CancellationTokenSource? _batchCts;
    private int _sampleCycleIndex;

    public MainForm()
        : this(
            new ImageClassifierService(),
            new ModelTrainerService(),
            new PredictionExportService())
    {
    }

    public MainForm(
        IImageClassifierService classifierService,
        IModelTrainerService trainerService,
        IPredictionExportService exportService)
    {
        _classifierService = classifierService ?? throw new ArgumentNullException(nameof(classifierService));
        _trainerService = trainerService ?? throw new ArgumentNullException(nameof(trainerService));
        _exportService = exportService ?? throw new ArgumentNullException(nameof(exportService));

        InitializeComponent();
        WireEvents();
    }

    private void WireEvents()
    {
        Shown += OnFormShown;

        // Sürükle-bırak desteği
        DragEnter += OnDragEnterFile;
        DragDrop += OnDragDropFile;
        _picSinglePreview.AllowDrop = true;
        _picSinglePreview.DragEnter += OnDragEnterFile;
        _picSinglePreview.DragDrop += OnDragDropFile;

        // Sekme 1: Tekli Tahmin Olayları
        _btnSelectImage.Click += OnSelectImageClick;
        _btnRandomSample.Click += OnRandomSampleClick;
        _btnExportHistory.Click += (_, _) => ExportPredictionsWithDialog(_sessionHistory, "tekli_tahmin_gecmisi");

        // Sekme 2: Toplu Klasör Tahmini Olayları
        _btnSelectBatchFolder.Click += OnSelectBatchFolderClick;
        _btnBatchSamples.Click += async (_, _) => await RunBatchPredictionAsync(ProjectPaths.SamplesDirectory, showDialogs: true);
        _btnCancelBatch.Click += (_, _) => _batchCts?.Cancel();
        _btnExportBatch.Click += (_, _) => ExportPredictionsWithDialog(_batchResults, "toplu_tahmin_sonuclari");
        _gridBatchResults.SelectionChanged += OnBatchRowSelectionChanged;

        // Sekme 3: Model Yönetimi ve Eğitim Olayları
        _btnBrowseModel.Click += OnBrowseModelClick;
        _btnReloadDefaultModel.Click += (_, _) => TryLoadModel(ProjectPaths.DefaultModelFilePath, showPopupOnError: true);
        _btnBrowseDataset.Click += OnBrowseDatasetClick;
        _btnTrainModel.Click += async (_, _) => await TrainModelFromUiAsync(_txtDatasetPath.Text, ProjectPaths.DefaultModelFilePath, showDialogOnFinish: true);
    }

    private async void OnFormShown(object? sender, EventArgs e)
    {
        _txtDatasetPath.Text = ProjectPaths.DatasetDirectory;
        _txtModelPath.Text = ProjectPaths.DefaultModelFilePath;

        try
        {
            SampleDatasetGenerator.EnsureDatasetAndSamples(
                ProjectPaths.DatasetDirectory,
                ProjectPaths.SamplesDirectory);
        }
        catch (Exception ex)
        {
            AppendTrainingLog($"[UYARI] Örnek veri seti kontrolü sırasında hata: {ex.Message}");
        }

        if (File.Exists(ProjectPaths.DefaultModelFilePath))
        {
            TryLoadModel(ProjectPaths.DefaultModelFilePath, showPopupOnError: false);
            UpdateDefaultMetricsCard();
        }
        else
        {
            UpdateAppStatus(AppStatus.ModelMissing, "Varsayılan ML.NET model dosyası bulunamadı. Otomatik eğitim başlatılabilir.");
            AppendTrainingLog("[BİLGİ] models/image_classifier_model.zip bulunamadı.");

            DialogResult answer = MessageBox.Show(
                this,
                "Eğitilmiş ML.NET model dosyası henüz oluşturulmamış.\n\nVarsayılan 5 kategorili veri seti üzerinden model şimdi eğitilsin mi?",
                "ML.NET Model Kurulumu",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (answer == DialogResult.Yes)
            {
                _tabControl.SelectedTab = _tabModelInfo;
                await TrainModelFromUiAsync(ProjectPaths.DatasetDirectory, ProjectPaths.DefaultModelFilePath, showDialogOnFinish: true);
            }
        }
    }

    public bool TryLoadModel(string modelPath, bool showPopupOnError)
    {
        try
        {
            _classifierService.LoadModel(modelPath);
            _txtModelPath.Text = _classifierService.LoadedModelPath ?? modelPath;

            string classes = _classifierService.KnownLabels.Count > 0
                ? string.Join(", ", _classifierService.KnownLabels)
                : "Bilinmiyor";

            _statusModelCategories.Text = $"Sınıflar ({_classifierService.KnownLabels.Count}): {classes}";
            UpdateAppStatus(AppStatus.Ready, $"Model yüklendi: {Path.GetFileName(modelPath)}");
            AppendTrainingLog($"[BAŞARILI] Model yüklendi: {modelPath}");
            AppendTrainingLog($"[BİLGİ] Tanımlı sınıflar ({_classifierService.KnownLabels.Count}): {classes}");
            return true;
        }
        catch (ModelNotReadyException mex)
        {
            UpdateAppStatus(AppStatus.ModelMissing, mex.Message.Replace('\n', ' '));
            AppendTrainingLog($"[HATA] {mex.Message}");
            if (showPopupOnError)
            {
                MessageBox.Show(this, mex.Message, "Model Yükleme Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            return false;
        }
        catch (Exception ex)
        {
            UpdateAppStatus(AppStatus.Error, $"Model hatası: {ex.Message}");
            if (showPopupOnError)
            {
                MessageBox.Show(this, ex.Message, "Beklenmeyen Model Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return false;
        }
    }

    public PredictionResult? ClassifyAndDisplaySingleImage(string filePath, bool showErrorDialog = true)
    {
        try
        {
            UpdateAppStatus(AppStatus.Predicting, $"Görüntü analiz ediliyor: {Path.GetFileName(filePath)}...");

            // Önce görüntüyü doğrula ve PictureBox için güvenli kopyasını al
            Bitmap previewBitmap = ImageFileValidator.LoadValidatedBitmap(filePath, out _);
            PredictionResult result = _classifierService.PredictSingleImage(filePath);

            ReplacePictureBoxImage(_picSinglePreview, previewBitmap);
            _lblImageMeta.Text = $"Dosya: {result.FileName}   |   Çözünürlük: {result.Dimensions} px   |   Boyut: {result.FileSizeKb:0.0} KB";

            CategoryMetadata meta = CategoryMetadata.Resolve(result.PredictedKey);
            _pnlResultBanner.BackColor = Color.FromArgb(242, 247, 255);
            _lblPredictedTitle.Text = $"{result.PredictedDisplayName}";
            _lblPredictedTitle.ForeColor = meta.AccentColor;
            _lblPredictedDesc.Text = $"Sınıf Etiketi: {result.PredictedKey}  —  {result.CategoryDescription}";
            _lblConfidenceBadge.Text = result.FormattedConfidence;
            _lblConfidenceBadge.ForeColor = meta.AccentColor;
            _lblInferenceMs.Text = $"Güven Skoru  ·  Süre: {result.InferenceTimeMs} ms";

            _barsSingle.SetScores(result.AllClassScores);
            PopulateClassScoresGrid(result.AllClassScores);

            _sessionHistory.Add(result);
            _statusSessionCount.Text = $"Tahmin Geçmişi: {_sessionHistory.Count}";
            UpdateAppStatus(
                AppStatus.Ready,
                $"Tahmin tamamlandı: {result.FileName} → {result.PredictedKey} ({result.FormattedConfidence})");

            return result;
        }
        catch (InvalidImageFileException imgEx)
        {
            UpdateAppStatus(AppStatus.Error, $"Geçersiz görüntü dosyası: {Path.GetFileName(filePath)}");
            if (showErrorDialog)
            {
                MessageBox.Show(this, imgEx.Message, "Geçersiz Görüntü Dosyası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            return null;
        }
        catch (ModelNotReadyException modEx)
        {
            UpdateAppStatus(AppStatus.ModelMissing, "Model hazır değil.");
            if (showErrorDialog)
            {
                MessageBox.Show(this, modEx.Message, "ML.NET Modeli Yüklenmedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            return null;
        }
        catch (Exception ex)
        {
            UpdateAppStatus(AppStatus.Error, $"Tahmin hatası: {ex.Message}");
            if (showErrorDialog)
            {
                MessageBox.Show(this, $"Görüntü sınıflandırılırken beklenmeyen bir hata oluştu:\n{ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return null;
        }
    }

    public async Task<IReadOnlyList<PredictionResult>> RunBatchPredictionAsync(string folderPath, bool showDialogs)
    {
        if (!Directory.Exists(folderPath))
        {
            UpdateAppStatus(AppStatus.Error, "Seçilen klasör bulunamadı.");
            if (showDialogs)
            {
                MessageBox.Show(this, $"Klasör bulunamadı:\n{folderPath}", "Klasör Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            return Array.Empty<PredictionResult>();
        }

        if (!_classifierService.IsModelLoaded)
        {
            if (showDialogs)
            {
                MessageBox.Show(this, "Toplu tahmin yapabilmek için önce geçerli bir ML.NET modeli yüklenmelidir.", "Model Eksik", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            return Array.Empty<PredictionResult>();
        }

        _batchCts?.Cancel();
        _batchCts?.Dispose();
        _batchCts = new CancellationTokenSource();

        SetBatchUiRunning(true);
        _gridBatchResults.Rows.Clear();
        _progressBatch.Value = 0;

        var progress = new Progress<(int current, int total, string fileName)>(report =>
        {
            if (report.total > 0)
            {
                _progressBatch.Maximum = report.total;
                _progressBatch.Value = Math.Min(report.current, report.total);
                _lblBatchSummary.Text = $"İşleniyor ({report.current}/{report.total}): {report.fileName}";
            }
        });

        try
        {
            UpdateAppStatus(AppStatus.BatchRunning, $"Klasördeki görüntüler sınıflandırılıyor: {folderPath}");
            IReadOnlyList<PredictionResult> results = await _classifierService.PredictDirectoryAsync(
                folderPath,
                includeSubdirectories: _chkIncludeSubfolders.Checked,
                progress: progress,
                cancellationToken: _batchCts.Token);

            _batchResults = results;
            if (results.Count == 0)
            {
                _lblBatchSummary.Text = "Seçilen klasörde desteklenen uzantıya sahip (.jpg, .png, .bmp, .gif) görüntü bulunamadı.";
                UpdateAppStatus(AppStatus.Ready, "Klasörde görüntü dosyası bulunamadı.");
                if (showDialogs)
                {
                    MessageBox.Show(this, _lblBatchSummary.Text, "Görüntü Bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                return results;
            }

            PopulateBatchGrid(results);
            BatchSummaryReport summary = BatchStatisticsCalculator.Summarize(results);
            _lblBatchSummary.Text = summary.FormattedSummaryText;
            UpdateAppStatus(AppStatus.Ready, $"Toplu tahmin tamamlandı: {summary.SuccessCount}/{summary.TotalFiles} görüntü başarıyla sınıflandırıldı.");
            return results;
        }
        catch (OperationCanceledException)
        {
            _lblBatchSummary.Text = "Toplu klasör tahmini kullanıcı tarafından durduruldu.";
            UpdateAppStatus(AppStatus.Ready, "Toplu işlem iptal edildi.");
            return Array.Empty<PredictionResult>();
        }
        catch (Exception ex)
        {
            UpdateAppStatus(AppStatus.Error, $"Toplu tahmin hatası: {ex.Message}");
            if (showDialogs)
            {
                MessageBox.Show(this, ex.Message, "Toplu Tahmin Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return Array.Empty<PredictionResult>();
        }
        finally
        {
            SetBatchUiRunning(false);
        }
    }

    public async Task<ModelTrainingReport?> TrainModelFromUiAsync(string datasetPath, string outputModelPath, bool showDialogOnFinish)
    {
        _btnTrainModel.Enabled = false;
        _btnBrowseDataset.Enabled = false;
        UpdateAppStatus(AppStatus.Training, "ML.NET modeli eğitiliyor, lütfen bekleyin...");
        AppendTrainingLog("────────────────────────────────────────────────────────");
        AppendTrainingLog($"[BAŞLATILDI] Veri seti: {datasetPath}");

        var progress = new Progress<string>(msg =>
        {
            AppendTrainingLog($"[{DateTime.Now:HH:mm:ss}] {msg}");
            _statusMainText.Text = msg;
        });

        try
        {
            ModelTrainingReport report = await _trainerService.TrainAndSaveModelAsync(
                datasetPath,
                outputModelPath,
                progress);

            UpdateMetricsCardWithReport(report);
            TryLoadModel(report.ModelFilePath, showPopupOnError: true);

            if (showDialogOnFinish)
            {
                MessageBox.Show(
                    this,
                    $"ML.NET modeli başarıyla eğitildi ve kaydedildi!\n\n" +
                    $"• Kategori Sayısı : {report.CategoryCount} ({string.Join(", ", report.Categories)})\n" +
                    $"• Toplam Görüntü  : {report.TotalImages}\n" +
                    $"• Mikro Doğruluk  : %{report.MicroAccuracy * 100:0.00}\n" +
                    $"• Makro Doğruluk  : %{report.MacroAccuracy * 100:0.00}\n" +
                    $"• Eğitim Süresi   : {report.DurationSeconds:0.00} sn\n" +
                    $"• Model Dosyası   : {Path.GetFileName(report.ModelFilePath)} ({report.ModelFileSizeKb:0.0} KB)",
                    "Model Eğitimi Tamamlandı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }

            return report;
        }
        catch (DatasetValidationException dex)
        {
            UpdateAppStatus(AppStatus.Error, "Veri seti doğrulama hatası.");
            AppendTrainingLog($"[DOĞRULAMA HATASI] {dex.Message}");
            if (showDialogOnFinish)
            {
                MessageBox.Show(this, dex.Message, "Geçersiz Veri Seti Klasörü", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            return null;
        }
        catch (Exception ex)
        {
            UpdateAppStatus(AppStatus.Error, $"Model eğitimi başarısız: {ex.Message}");
            AppendTrainingLog($"[KRİTİK HATA] {ex.Message}");
            if (showDialogOnFinish)
            {
                MessageBox.Show(this, $"Model eğitimi sırasında hata oluştu:\n{ex.Message}", "Eğitim Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            return null;
        }
        finally
        {
            _btnTrainModel.Enabled = true;
            _btnBrowseDataset.Enabled = true;
        }
    }

    public void SelectTabIndex(int index)
    {
        if (index >= 0 && index < _tabControl.TabCount)
        {
            _tabControl.SelectedIndex = index;
        }
    }

    private void OnSelectImageClick(object? sender, EventArgs e)
    {
        using var ofd = new OpenFileDialog
        {
            Title = "Sınıflandırılacak Görüntüyü Seçin",
            Filter = ImageFileValidator.FileDialogFilter,
            InitialDirectory = Directory.Exists(ProjectPaths.SamplesDirectory)
                ? ProjectPaths.SamplesDirectory
                : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
        };

        if (ofd.ShowDialog(this) == DialogResult.OK)
        {
            ClassifyAndDisplaySingleImage(ofd.FileName, showErrorDialog: true);
        }
    }

    private void OnRandomSampleClick(object? sender, EventArgs e)
    {
        if (!Directory.Exists(ProjectPaths.SamplesDirectory))
        {
            SampleDatasetGenerator.EnsureDatasetAndSamples(ProjectPaths.DatasetDirectory, ProjectPaths.SamplesDirectory);
        }

        string[] sampleFiles = Directory.GetFiles(ProjectPaths.SamplesDirectory)
            .Where(ImageFileValidator.HasSupportedExtension)
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (sampleFiles.Length == 0)
        {
            MessageBox.Show(this, "Örnek görüntü klasöründe (samples/) test dosyası bulunamadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string picked = sampleFiles[_sampleCycleIndex % sampleFiles.Length];
        _sampleCycleIndex++;
        ClassifyAndDisplaySingleImage(picked, showErrorDialog: true);
    }

    private async void OnSelectBatchFolderClick(object? sender, EventArgs e)
    {
        using var fbd = new FolderBrowserDialog
        {
            Description = "Toplu olarak sınıflandırılacak görüntülerin bulunduğu klasörü seçin",
            SelectedPath = Directory.Exists(ProjectPaths.SamplesDirectory)
                ? ProjectPaths.SamplesDirectory
                : ProjectPaths.RepositoryRoot
        };

        if (fbd.ShowDialog(this) == DialogResult.OK)
        {
            await RunBatchPredictionAsync(fbd.SelectedPath, showDialogs: true);
        }
    }

    private void OnBatchRowSelectionChanged(object? sender, EventArgs e)
    {
        if (_gridBatchResults.SelectedRows.Count == 0)
        {
            return;
        }

        if (_gridBatchResults.SelectedRows[0].Tag is not PredictionResult item)
        {
            return;
        }

        _lblBatchPreviewCaption.Text = item.IsSuccess
            ? $"🔎 {item.FileName} → {item.PredictedKey} ({item.FormattedConfidence})"
            : $"⚠️ {item.FileName} — Hatalı Dosya";

        _barsBatch.SetScores(item.AllClassScores);

        try
        {
            if (File.Exists(item.ImagePath))
            {
                Bitmap bmp = ImageFileValidator.LoadValidatedBitmap(item.ImagePath, out _);
                ReplacePictureBoxImage(_picBatchPreview, bmp);
            }
        }
        catch
        {
            ReplacePictureBoxImage(_picBatchPreview, null);
        }
    }

    private void OnBrowseModelClick(object? sender, EventArgs e)
    {
        using var ofd = new OpenFileDialog
        {
            Title = "Eğitilmiş ML.NET Model Dosyası (.zip) Seçin",
            Filter = "ML.NET Model Dosyası (*.zip)|*.zip|Tüm Dosyalar (*.*)|*.*",
            InitialDirectory = Directory.Exists(ProjectPaths.ModelsDirectory)
                ? ProjectPaths.ModelsDirectory
                : ProjectPaths.RepositoryRoot
        };

        if (ofd.ShowDialog(this) == DialogResult.OK)
        {
            TryLoadModel(ofd.FileName, showPopupOnError: true);
        }
    }

    private void OnBrowseDatasetClick(object? sender, EventArgs e)
    {
        using var fbd = new FolderBrowserDialog
        {
            Description = "Alt klasörlerinde kategori etiketli görüntüler bulunan veri seti klasörünü seçin",
            SelectedPath = Directory.Exists(_txtDatasetPath.Text) ? _txtDatasetPath.Text : ProjectPaths.DatasetDirectory
        };

        if (fbd.ShowDialog(this) == DialogResult.OK)
        {
            _txtDatasetPath.Text = fbd.SelectedPath;
        }
    }

    private void ExportPredictionsWithDialog(IReadOnlyCollection<PredictionResult> items, string defaultBaseName)
    {
        if (items.Count == 0)
        {
            MessageBox.Show(
                this,
                "Henüz kaydedilecek bir tahmin sonucu bulunmuyor. Lütfen önce en az bir görüntüyü sınıflandırın.",
                "Kayıt Edilecek Sonuç Yok",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        using var sfd = new SaveFileDialog
        {
            Title = "Tahmin Sonuçlarını Dosyaya Kaydet",
            Filter = _exportService.SaveDialogFilter,
            FileName = $"{defaultBaseName}_{DateTime.Now:yyyyMMdd_HHmm}.csv"
        };

        if (sfd.ShowDialog(this) == DialogResult.OK)
        {
            try
            {
                _exportService.ExportResults(items, sfd.FileName);
                UpdateAppStatus(AppStatus.Ready, $"Sonuçlar kaydedildi: {Path.GetFileName(sfd.FileName)}");
                MessageBox.Show(
                    this,
                    $"{items.Count} adet tahmin sonucu başarıyla kaydedildi:\n{sfd.FileName}",
                    "Dışa Aktarma Başarılı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Dosya kaydedilirken hata oluştu:\n{ex.Message}", "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void OnDragEnterFile(object? sender, DragEventArgs e)
    {
        e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true
            ? DragDropEffects.Copy
            : DragDropEffects.None;
    }

    private void OnDragDropFile(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is not string[] droppedPaths || droppedPaths.Length == 0)
        {
            return;
        }

        string first = droppedPaths[0];
        if (Directory.Exists(first))
        {
            _tabControl.SelectedTab = _tabBatch;
            _ = RunBatchPredictionAsync(first, showDialogs: true);
        }
        else
        {
            _tabControl.SelectedTab = _tabSingle;
            ClassifyAndDisplaySingleImage(first, showErrorDialog: true);
        }
    }

    private void PopulateClassScoresGrid(IReadOnlyList<ClassScoreItem> scores)
    {
        _gridClassScores.Rows.Clear();
        foreach (ClassScoreItem s in scores)
        {
            int rowIdx = _gridClassScores.Rows.Add(
                $"#{s.Rank}",
                s.CategoryKey,
                s.DisplayName,
                s.FormattedPercentage);

            if (s.Rank == 1)
            {
                _gridClassScores.Rows[rowIdx].DefaultCellStyle.Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold);
                _gridClassScores.Rows[rowIdx].DefaultCellStyle.BackColor = Color.FromArgb(240, 253, 244);
            }
        }
    }

    private void PopulateBatchGrid(IReadOnlyList<PredictionResult> results)
    {
        _gridBatchResults.Rows.Clear();
        for (int i = 0; i < results.Count; i++)
        {
            PredictionResult r = results[i];
            int idx = _gridBatchResults.Rows.Add(
                i + 1,
                r.FileName,
                r.IsSuccess ? r.PredictedDisplayName : "⚠️ Hata",
                r.FormattedConfidence,
                r.Dimensions,
                r.IsSuccess ? $"{r.InferenceTimeMs} ms" : "-");

            _gridBatchResults.Rows[idx].Tag = r;
            if (!r.IsSuccess)
            {
                _gridBatchResults.Rows[idx].DefaultCellStyle.BackColor = Color.FromArgb(254, 242, 242);
            }
        }

        if (_gridBatchResults.Rows.Count > 0)
        {
            _gridBatchResults.Rows[0].Selected = true;
            OnBatchRowSelectionChanged(this, EventArgs.Empty);
        }
    }

    private void SetBatchUiRunning(bool running)
    {
        _btnSelectBatchFolder.Enabled = !running;
        _btnBatchSamples.Enabled = !running;
        _btnCancelBatch.Enabled = running;
        _btnExportBatch.Enabled = !running;
    }

    private void UpdateDefaultMetricsCard()
    {
        double sizeKb = File.Exists(ProjectPaths.DefaultModelFilePath)
            ? Math.Round(new FileInfo(ProjectPaths.DefaultModelFilePath).Length / 1024.0, 1)
            : 0;

        string classes = _classifierService.KnownLabels.Count > 0
            ? string.Join(", ", _classifierService.KnownLabels)
            : string.Join(", ", SampleDatasetGenerator.DefaultCategories);

        _lblMetricsSummary.Text =
            "📈 AKTİF ML.NET MODEL VE VERİ SETİ ÖZETİ\n" +
            "────────────────────────────────────────\n" +
            $"• Model Durumu      : Hazır ({sizeKb:0.0} KB)\n" +
            $"• Kategori Sayısı   : {_classifierService.KnownLabels.Count} Sınıf\n" +
            $"• Sınıf Etiketleri  : {classes}\n" +
            "• Eğitim Veri Seti  : 160 etiketli görüntü (kategori başına 32 görüntü)\n" +
            "• Öznitelik Boyutu  : 64x64x3 RGB Piksel Vektörü (12.288 öznitelik)\n" +
            "• Sınıflandırıcı    : LbfgsMaximumEntropy (Multiclass Softmax)\n" +
            $"• Çalışma Ortamı    : CPU ({Environment.ProcessorCount} Çekirdek · .NET 10 Windows)";
    }

    private void UpdateMetricsCardWithReport(ModelTrainingReport report)
    {
        _lblMetricsSummary.Text =
            "📈 SON EĞİTİM DOĞRULAMA METRİKLERİ\n" +
            "────────────────────────────────────────\n" +
            $"• Eğitim Tarihi     : {report.TrainedAt:dd.MM.yyyy HH:mm:ss}\n" +
            $"• Kategori Sayısı   : {report.CategoryCount} ({string.Join(", ", report.Categories)})\n" +
            $"• Toplam Görüntü    : {report.TotalImages} adet\n" +
            $"• Mikro Doğruluk    : %{report.MicroAccuracy * 100:0.00}\n" +
            $"• Makro Doğruluk    : %{report.MacroAccuracy * 100:0.00}\n" +
            $"• Log-Loss Değeri   : {report.LogLoss:0.0000}\n" +
            $"• Eğitim Süresi     : {report.DurationSeconds:0.00} saniye ({report.ModelFileSizeKb:0.0} KB)\n" +
            $"• Eğitim Ortamı     : {report.ExecutionEnvironment}";
    }

    private void UpdateAppStatus(AppStatus status, string statusMessage)
    {
        _statusMainText.Text = statusMessage;

        switch (status)
        {
            case AppStatus.Ready:
                _lblStatusBadge.Text = "● MODEL HAZIR";
                _lblStatusBadge.BackColor = UITheme.SuccessAccent;
                break;
            case AppStatus.Predicting:
                _lblStatusBadge.Text = "▶ TAHMİN EDİLİYOR";
                _lblStatusBadge.BackColor = UITheme.PrimaryAccent;
                break;
            case AppStatus.BatchRunning:
                _lblStatusBadge.Text = "📁 TOPLU ANALİZ";
                _lblStatusBadge.BackColor = Color.FromArgb(79, 70, 229);
                break;
            case AppStatus.Training:
                _lblStatusBadge.Text = "⚙ EĞİTİLİYOR";
                _lblStatusBadge.BackColor = UITheme.WarningAccent;
                break;
            case AppStatus.ModelMissing:
                _lblStatusBadge.Text = "⚠ MODEL EKSİK";
                _lblStatusBadge.BackColor = UITheme.WarningAccent;
                break;
            case AppStatus.Error:
                _lblStatusBadge.Text = "✖ HATA";
                _lblStatusBadge.BackColor = UITheme.DangerAccent;
                break;
        }
    }

    private void AppendTrainingLog(string line)
    {
        if (_txtTrainingLog.IsDisposed)
        {
            return;
        }

        _txtTrainingLog.AppendText(line + Environment.NewLine);
    }

    private static void ReplacePictureBoxImage(PictureBox box, Image? newImage)
    {
        Image? previous = box.Image;
        box.Image = newImage;
        previous?.Dispose();
    }

    private void DisposeServices()
    {
        CancellationTokenSource? cts = Interlocked.Exchange(ref _batchCts, null);
        if (cts is not null)
        {
            try
            {
                cts.Cancel();
            }
            catch (ObjectDisposedException)
            {
            }
            cts.Dispose();
        }

        _classifierService.Dispose();
    }
}
