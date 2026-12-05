#nullable enable
using ImageClassifierApp.UI;

namespace ImageClassifierApp.Forms;

public partial class MainForm
{
    private System.ComponentModel.IContainer? components = null;

    // Üst Başlık Bileşenleri
    private Panel _pnlHeader = null!;
    private Label _lblAppTitle = null!;
    private Label _lblAppSubtitle = null!;
    private Label _lblStatusBadge = null!;

    // Ana Sekme Kontrolü
    private TabControl _tabControl = null!;
    private TabPage _tabSingle = null!;
    private TabPage _tabBatch = null!;
    private TabPage _tabModelInfo = null!;

    // Sekme 1: Tekli Görüntü Sınıflandırma
    private PictureBox _picSinglePreview = null!;
    private Label _lblImageMeta = null!;
    private Button _btnSelectImage = null!;
    private Button _btnRandomSample = null!;
    private Button _btnExportHistory = null!;
    private Panel _pnlResultBanner = null!;
    private Label _lblPredictedTitle = null!;
    private Label _lblPredictedDesc = null!;
    private Label _lblConfidenceBadge = null!;
    private Label _lblInferenceMs = null!;
    private ConfidenceBarsControl _barsSingle = null!;
    private DataGridView _gridClassScores = null!;

    // Sekme 2: Toplu Klasör Tahmini
    private Button _btnSelectBatchFolder = null!;
    private Button _btnBatchSamples = null!;
    private CheckBox _chkIncludeSubfolders = null!;
    private Button _btnCancelBatch = null!;
    private Button _btnExportBatch = null!;
    private ProgressBar _progressBatch = null!;
    private Label _lblBatchSummary = null!;
    private DataGridView _gridBatchResults = null!;
    private PictureBox _picBatchPreview = null!;
    private Label _lblBatchPreviewCaption = null!;
    private ConfidenceBarsControl _barsBatch = null!;

    // Sekme 3: Model Eğitimi ve Proje Bilgisi
    private TextBox _txtModelPath = null!;
    private Button _btnBrowseModel = null!;
    private Button _btnReloadDefaultModel = null!;
    private TextBox _txtDatasetPath = null!;
    private Button _btnBrowseDataset = null!;
    private Button _btnTrainModel = null!;
    private TextBox _txtTrainingLog = null!;
    private Label _lblMetricsSummary = null!;
    private Label _lblAboutStudent = null!;

    // Alt Durum Çubuğu
    private StatusStrip _statusStrip = null!;
    private ToolStripStatusLabel _statusMainText = null!;
    private ToolStripStatusLabel _statusModelCategories = null!;
    private ToolStripStatusLabel _statusSessionCount = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            components?.Dispose();
            _picSinglePreview?.Image?.Dispose();
            _picBatchPreview?.Image?.Dispose();
            DisposeServices();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        SuspendLayout();

        Text = "YMH219 — ML.NET Image Classifier (Görüntü Sınıflandırma Stüdyosu)";
        ClientSize = new Size(1280, 800);
        MinimumSize = new Size(1080, 700);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = UITheme.AppBackground;
        Font = UITheme.BodyFont;
        AllowDrop = true;

        BuildHeaderPanel();
        BuildStatusStrip();
        BuildTabs();

        Controls.Add(_tabControl);
        Controls.Add(_statusStrip);
        Controls.Add(_pnlHeader);

        ResumeLayout(false);
        PerformLayout();
    }

    private void BuildHeaderPanel()
    {
        _pnlHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 68,
            BackColor = UITheme.HeaderBackground,
            Padding = new Padding(20, 10, 20, 10)
        };

        _lblAppTitle = new Label
        {
            Text = "🧠 ML.NET Vision Studio — Görüntü Sınıflandırma",
            Font = UITheme.TitleFont,
            ForeColor = Color.White,
            AutoSize = true,
            Location = new Point(20, 10)
        };

        _lblAppSubtitle = new Label
        {
            Text = "Nesne Tabanlı Programlama (YMH 219)  ·  Microsoft.ML Çok Sınıflı Görüntü Analizi ve Tahmin Uygulaması",
            Font = UITheme.SmallFont,
            ForeColor = Color.FromArgb(148, 163, 184),
            AutoSize = true,
            Location = new Point(22, 40)
        };

        var badgeHost = new Panel
        {
            Dock = DockStyle.Right,
            Width = 205,
            Padding = new Padding(0, 7, 0, 7),
            BackColor = Color.Transparent
        };

        _lblStatusBadge = new Label
        {
            Text = "● HAZIRLANIYOR",
            Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = UITheme.SuccessAccent,
            TextAlign = ContentAlignment.MiddleCenter,
            Dock = DockStyle.Fill
        };
        badgeHost.Controls.Add(_lblStatusBadge);

        _pnlHeader.Controls.Add(badgeHost);
        _pnlHeader.Controls.Add(_lblAppSubtitle);
        _pnlHeader.Controls.Add(_lblAppTitle);
    }

    private void BuildStatusStrip()
    {
        _statusStrip = new StatusStrip
        {
            BackColor = Color.White,
            SizingGrip = true
        };

        _statusMainText = new ToolStripStatusLabel("Hazır.")
        {
            Spring = true,
            TextAlign = ContentAlignment.MiddleLeft
        };

        _statusModelCategories = new ToolStripStatusLabel("Sınıflar: -")
        {
            BorderSides = ToolStripStatusLabelBorderSides.Left,
            Padding = new Padding(10, 0, 10, 0)
        };

        _statusSessionCount = new ToolStripStatusLabel("Tahmin Geçmişi: 0")
        {
            BorderSides = ToolStripStatusLabelBorderSides.Left,
            Padding = new Padding(10, 0, 10, 0)
        };

        _statusStrip.Items.AddRange([_statusMainText, _statusModelCategories, _statusSessionCount]);
    }

    private void BuildTabs()
    {
        _tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 9.8f, FontStyle.Regular),
            Padding = new Point(14, 7)
        };

        _tabSingle = new TabPage("🔍 Tekli Görüntü Sınıflandırma")
        {
            BackColor = UITheme.AppBackground,
            Padding = new Padding(14)
        };

        _tabBatch = new TabPage("📁 Toplu Klasör Tahmini (Batch)")
        {
            BackColor = UITheme.AppBackground,
            Padding = new Padding(14)
        };

        _tabModelInfo = new TabPage("⚙️ Model Eğitimi & Proje Bilgisi")
        {
            BackColor = UITheme.AppBackground,
            Padding = new Padding(14)
        };

        BuildSinglePredictionTab();
        BuildBatchPredictionTab();
        BuildModelAndAboutTab();

        _tabControl.TabPages.Add(_tabSingle);
        _tabControl.TabPages.Add(_tabBatch);
        _tabControl.TabPages.Add(_tabModelInfo);
    }

    private void BuildSinglePredictionTab()
    {
        var mainSplit = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        mainSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 46f));
        mainSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 54f));

        // Sol Kart: Görüntü Seçimi ve PictureBox Önizlemesi
        var leftCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UITheme.CardBackground,
            Padding = new Padding(16),
            Margin = new Padding(0, 0, 8, 0)
        };

        var leftLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4
        };
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30f));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 50f));

        var lblPreviewHeader = new Label
        {
            Text = "🖼️ Seçilen Görüntü Önizlemesi (PictureBox)\nİpucu: Bilgisayarınızdan bir görüntüyü doğrudan bu alana sürükleyip bırakabilirsiniz.",
            Font = UITheme.SmallFont,
            ForeColor = UITheme.TextSecondary,
            Dock = DockStyle.Fill
        };

        _picSinglePreview = new PictureBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(15, 23, 42),
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle
        };

        _lblImageMeta = new Label
        {
            Text = "Dosya seçilmedi",
            Font = UITheme.SmallFont,
            ForeColor = UITheme.TextSecondary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        var buttonFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 4, 0, 0)
        };

        _btnSelectImage = UITheme.CreateStyledButton("📂 Görüntü Seç...", UITheme.PrimaryAccent, 152, 38);
        _btnRandomSample = UITheme.CreateStyledButton("🎲 Örnek Test Görüntüsü", Color.FromArgb(79, 70, 229), 182, 38);
        _btnExportHistory = UITheme.CreateStyledButton("💾 Sonuçları Kaydet", UITheme.NeutralSlate, 156, 38);
        _btnRandomSample.Margin = new Padding(8, 3, 3, 3);
        _btnExportHistory.Margin = new Padding(8, 3, 3, 3);

        buttonFlow.Controls.AddRange([_btnSelectImage, _btnRandomSample, _btnExportHistory]);

        leftLayout.Controls.Add(lblPreviewHeader, 0, 0);
        leftLayout.Controls.Add(_picSinglePreview, 0, 1);
        leftLayout.Controls.Add(_lblImageMeta, 0, 2);
        leftLayout.Controls.Add(buttonFlow, 0, 3);
        leftCard.Controls.Add(leftLayout);

        // Sağ Kart: Tahmin Sonucu ve Tüm Sınıfların Güven Skorları
        var rightCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UITheme.CardBackground,
            Padding = new Padding(16),
            Margin = new Padding(8, 0, 0, 0)
        };

        var rightLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5
        };
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 118f));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 195f));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _pnlResultBanner = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(239, 246, 255),
            Padding = new Padding(16, 10, 16, 10)
        };

        var bannerGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = Color.Transparent
        };
        bannerGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68f));
        bannerGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32f));
        bannerGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));
        bannerGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        _lblPredictedTitle = new Label
        {
            Text = "Henüz Görüntü Seçilmedi",
            Font = new Font("Segoe UI Semibold", 15.5f, FontStyle.Bold),
            ForeColor = UITheme.TextPrimary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft
        };

        _lblPredictedDesc = new Label
        {
            Text = "Tahmin almak için sol panelden bir görüntü seçin veya 'Örnek Test Görüntüsü' butonuna tıklayın.",
            Font = UITheme.BodyFont,
            ForeColor = UITheme.TextSecondary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.TopLeft
        };

        _lblConfidenceBadge = new Label
        {
            Text = "%0.00",
            Font = new Font("Segoe UI", 21f, FontStyle.Bold),
            ForeColor = UITheme.PrimaryAccent,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight
        };

        _lblInferenceMs = new Label
        {
            Text = "Güven Skoru  ·  Süre: -",
            Font = UITheme.SmallFont,
            ForeColor = UITheme.TextSecondary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.TopRight
        };

        bannerGrid.Controls.Add(_lblPredictedTitle, 0, 0);
        bannerGrid.Controls.Add(_lblConfidenceBadge, 1, 0);
        bannerGrid.Controls.Add(_lblPredictedDesc, 0, 1);
        bannerGrid.Controls.Add(_lblInferenceMs, 1, 1);
        _pnlResultBanner.Controls.Add(bannerGrid);

        var lblBarsHeader = new Label
        {
            Text = "📊 Tüm Sınıfların Güven Skorları (Olasılık Dağılım Grafiği)",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.TextPrimary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft
        };

        _barsSingle = new ConfidenceBarsControl
        {
            Dock = DockStyle.Fill
        };

        var lblGridHeader = new Label
        {
            Text = "📋 Sınıf Bazlı Ayrıntılı Olasılık Tablosu",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.TextPrimary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft
        };

        _gridClassScores = new DataGridView { Dock = DockStyle.Fill };
        UITheme.StyleDataGridView(_gridClassScores);
        _gridClassScores.Columns.Add(new DataGridViewTextBoxColumn { Name = "Rank", HeaderText = "Sıra", FillWeight = 14f });
        _gridClassScores.Columns.Add(new DataGridViewTextBoxColumn { Name = "Code", HeaderText = "Sınıf Etiketi", FillWeight = 26f });
        _gridClassScores.Columns.Add(new DataGridViewTextBoxColumn { Name = "Display", HeaderText = "Kategori Açıklaması", FillWeight = 36f });
        _gridClassScores.Columns.Add(new DataGridViewTextBoxColumn { Name = "Score", HeaderText = "Güven Skoru (%)", FillWeight = 24f });

        rightLayout.Controls.Add(_pnlResultBanner, 0, 0);
        rightLayout.Controls.Add(lblBarsHeader, 0, 1);
        rightLayout.Controls.Add(_barsSingle, 0, 2);
        rightLayout.Controls.Add(lblGridHeader, 0, 3);
        rightLayout.Controls.Add(_gridClassScores, 0, 4);
        rightCard.Controls.Add(rightLayout);

        mainSplit.Controls.Add(leftCard, 0, 0);
        mainSplit.Controls.Add(rightCard, 1, 0);
        _tabSingle.Controls.Add(mainSplit);
    }

    private void BuildBatchPredictionTab()
    {
        var outerLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        outerLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54f));
        outerLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 64f));
        outerLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // Üst Araç Çubuğu
        var toolbarCard = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            BackColor = UITheme.CardBackground,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(10, 7, 10, 7)
        };

        _btnSelectBatchFolder = UITheme.CreateStyledButton("📂 Klasör Seç ve Tahmin Et", UITheme.PrimaryAccent, 210, 36);
        _btnBatchSamples = UITheme.CreateStyledButton("🧪 Örnek Klasörü (samples/) Tara", Color.FromArgb(79, 70, 229), 235, 36);
        _chkIncludeSubfolders = new CheckBox
        {
            Text = "Alt klasörleri dahil et",
            AutoSize = true,
            Font = UITheme.BodyFont,
            ForeColor = UITheme.TextPrimary,
            Margin = new Padding(14, 9, 10, 0)
        };
        _btnCancelBatch = UITheme.CreateStyledButton("⏹ Durdur", UITheme.DangerAccent, 105, 36);
        _btnCancelBatch.Enabled = false;
        _btnExportBatch = UITheme.CreateStyledButton("💾 Sonuçları Kaydet (CSV/JSON/TXT)", UITheme.SuccessAccent, 285, 36);

        _btnBatchSamples.Margin = new Padding(8, 2, 2, 2);
        _btnCancelBatch.Margin = new Padding(8, 2, 2, 2);
        _btnExportBatch.Margin = new Padding(12, 2, 2, 2);

        toolbarCard.Controls.AddRange([
            _btnSelectBatchFolder,
            _btnBatchSamples,
            _chkIncludeSubfolders,
            _btnCancelBatch,
            _btnExportBatch
        ]);

        // İlerleme ve Özet Çubuğu
        var progressCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UITheme.CardBackground,
            Padding = new Padding(12, 6, 12, 6),
            Margin = new Padding(0, 6, 0, 6)
        };

        _progressBatch = new ProgressBar
        {
            Dock = DockStyle.Top,
            Height = 14,
            Style = ProgressBarStyle.Continuous
        };

        _lblBatchSummary = new Label
        {
            Text = "Henüz toplu klasör tahmini çalıştırılmadı. Bir klasör seçerek içindeki tüm görüntüleri tek seferde sınıflandırabilirsiniz.",
            Dock = DockStyle.Bottom,
            Height = 22,
            Font = UITheme.SmallFont,
            ForeColor = UITheme.TextSecondary
        };

        progressCard.Controls.Add(_lblBatchSummary);
        progressCard.Controls.Add(_progressBatch);

        // Alt Tablo + Seçili Görüntü İnceleyici
        var contentSplit = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        contentSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));
        contentSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));

        var tableCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UITheme.CardBackground,
            Padding = new Padding(12),
            Margin = new Padding(0, 0, 8, 0)
        };

        _gridBatchResults = new DataGridView { Dock = DockStyle.Fill };
        UITheme.StyleDataGridView(_gridBatchResults);
        _gridBatchResults.Columns.Add(new DataGridViewTextBoxColumn { Name = "Idx", HeaderText = "#", FillWeight = 8f });
        _gridBatchResults.Columns.Add(new DataGridViewTextBoxColumn { Name = "File", HeaderText = "Dosya Adı", FillWeight = 26f });
        _gridBatchResults.Columns.Add(new DataGridViewTextBoxColumn { Name = "Predicted", HeaderText = "Tahmin Edilen Sınıf", FillWeight = 26f });
        _gridBatchResults.Columns.Add(new DataGridViewTextBoxColumn { Name = "Conf", HeaderText = "Güven (%)", FillWeight = 15f });
        _gridBatchResults.Columns.Add(new DataGridViewTextBoxColumn { Name = "Dim", HeaderText = "Boyut", FillWeight = 13f });
        _gridBatchResults.Columns.Add(new DataGridViewTextBoxColumn { Name = "Ms", HeaderText = "Süre", FillWeight = 12f });
        tableCard.Controls.Add(_gridBatchResults);

        var inspectorCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UITheme.CardBackground,
            Padding = new Padding(12),
            Margin = new Padding(8, 0, 0, 0)
        };

        var inspectorLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        inspectorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));
        inspectorLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 55f));
        inspectorLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 45f));

        _lblBatchPreviewCaption = new Label
        {
            Text = "🔎 Seçili Satır Önizlemesi",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.TextPrimary,
            Dock = DockStyle.Fill
        };

        _picBatchPreview = new PictureBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(15, 23, 42),
            SizeMode = PictureBoxSizeMode.Zoom,
            BorderStyle = BorderStyle.FixedSingle
        };

        _barsBatch = new ConfidenceBarsControl
        {
            Dock = DockStyle.Fill
        };

        inspectorLayout.Controls.Add(_lblBatchPreviewCaption, 0, 0);
        inspectorLayout.Controls.Add(_picBatchPreview, 0, 1);
        inspectorLayout.Controls.Add(_barsBatch, 0, 2);
        inspectorCard.Controls.Add(inspectorLayout);

        contentSplit.Controls.Add(tableCard, 0, 0);
        contentSplit.Controls.Add(inspectorCard, 1, 0);

        outerLayout.Controls.Add(toolbarCard, 0, 0);
        outerLayout.Controls.Add(progressCard, 0, 1);
        outerLayout.Controls.Add(contentSplit, 0, 2);
        _tabBatch.Controls.Add(outerLayout);
    }

    private void BuildModelAndAboutTab()
    {
        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1
        };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));

        // Sol Kart: Model Dosyası Seçimi ve ML.NET Model Eğitimi
        var leftCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UITheme.CardBackground,
            Padding = new Padding(16),
            Margin = new Padding(0, 0, 8, 0)
        };

        var leftLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 7
        };
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28f));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32f));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));
        leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        var lblModelSection = new Label
        {
            Text = "📦 Aktif ML.NET Model Dosyası (.zip)",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.TextPrimary,
            Dock = DockStyle.Fill
        };

        _txtModelPath = new TextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            Font = UITheme.BodyFont
        };

        var modelBtnFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight
        };
        _btnBrowseModel = UITheme.CreateStyledButton("📂 Başka Model (.zip) Yükle", UITheme.PrimaryAccent, 210, 34);
        _btnReloadDefaultModel = UITheme.CreateStyledButton("🔄 Varsayılan Modeli Yükle", UITheme.NeutralSlate, 200, 34);
        _btnReloadDefaultModel.Margin = new Padding(8, 3, 3, 3);
        modelBtnFlow.Controls.AddRange([_btnBrowseModel, _btnReloadDefaultModel]);

        var lblDatasetSection = new Label
        {
            Text = "🏋️ Etiketli Klasörden Yeni ML.NET Modeli Eğit (dataset/<Kategori>/*.jpg)",
            Font = UITheme.SectionFont,
            ForeColor = UITheme.TextPrimary,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.BottomLeft
        };

        _txtDatasetPath = new TextBox
        {
            Dock = DockStyle.Fill,
            Font = UITheme.BodyFont
        };

        var trainBtnFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight
        };
        _btnBrowseDataset = UITheme.CreateStyledButton("📂 Veri Seti Klasörü Seç", UITheme.NeutralSlate, 195, 34);
        _btnTrainModel = UITheme.CreateStyledButton("🚀 ML.NET Modelini Şimdi Eğit", UITheme.SuccessAccent, 235, 34);
        _btnTrainModel.Margin = new Padding(8, 3, 3, 3);
        trainBtnFlow.Controls.AddRange([_btnBrowseDataset, _btnTrainModel]);

        _txtTrainingLog = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BackColor = Color.FromArgb(15, 23, 42),
            ForeColor = Color.FromArgb(226, 232, 240),
            Font = UITheme.MonoFont
        };

        leftLayout.Controls.Add(lblModelSection, 0, 0);
        leftLayout.Controls.Add(_txtModelPath, 0, 1);
        leftLayout.Controls.Add(modelBtnFlow, 0, 2);
        leftLayout.Controls.Add(lblDatasetSection, 0, 3);
        leftLayout.Controls.Add(_txtDatasetPath, 0, 4);
        leftLayout.Controls.Add(trainBtnFlow, 0, 5);
        leftLayout.Controls.Add(_txtTrainingLog, 0, 6);
        leftCard.Controls.Add(leftLayout);

        // Sağ Kart: Doğruluk Metrikleri ve Öğrenci Bilgileri
        var rightCard = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = UITheme.CardBackground,
            Padding = new Padding(18),
            Margin = new Padding(8, 0, 0, 0)
        };

        var rightLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 48f));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 52f));

        _lblMetricsSummary = new Label
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(248, 250, 252),
            Padding = new Padding(14),
            Font = UITheme.BodyFont,
            ForeColor = UITheme.TextPrimary,
            Text = "📈 Model ve Veri Seti Bilgileri yükleniyor..."
        };

        _lblAboutStudent = new Label
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(239, 246, 255),
            Padding = new Padding(14),
            Margin = new Padding(0, 12, 0, 0),
            Font = UITheme.BodyFont,
            ForeColor = UITheme.TextPrimary,
            Text =
                "👨‍🎓 ÖĞRENCİ VE DERS BİLGİLERİ\n" +
                "────────────────────────────────────────\n" +
                "• Adı Soyadı        : Gürkan Özkan\n" +
                "• Öğrenci Numarası  : 250542023\n" +
                "• Üniversite / Bölüm: Fırat Üniversitesi · Yazılım Mühendisliği\n" +
                "• Ders              : Nesne Tabanlı Programlama (YMH 219)\n" +
                "• Ödev              : ML.NET ile Görüntü Sınıflandırma\n" +
                "• Depo Adı          : YMH219-ImageClassifier\n\n" +
                "🛠️ KULLANILAN MİMARİ VE KÜTÜPHANELER\n" +
                "• Microsoft.ML & Microsoft.ML.ImageAnalytics (v4.0)\n" +
                "• Görüntü Hattı: LoadImages → Resize(64x64) → ExtractPixels → L-BFGS\n" +
                "• Katmanlı OOP Tasarım: Models · Interfaces · Services · Exceptions · UI"
        };

        rightLayout.Controls.Add(_lblMetricsSummary, 0, 0);
        rightLayout.Controls.Add(_lblAboutStudent, 0, 1);
        rightCard.Controls.Add(rightLayout);

        split.Controls.Add(leftCard, 0, 0);
        split.Controls.Add(rightCard, 1, 0);
        _tabModelInfo.Controls.Add(split);
    }
}
