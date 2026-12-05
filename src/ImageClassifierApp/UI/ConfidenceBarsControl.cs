using System.Drawing.Drawing2D;
using ImageClassifierApp.Models;

namespace ImageClassifierApp.UI;

/// <summary>
/// Tüm sınıfların olasılık değerlerini renk kodlu yatay çubuklar halinde çizen özel WinForms bileşeni.
/// </summary>
public sealed class ConfidenceBarsControl : Control
{
    private IReadOnlyList<ClassScoreItem> _scores = Array.Empty<ClassScoreItem>();

    public ConfidenceBarsControl()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    public void SetScores(IReadOnlyList<ClassScoreItem>? scores)
    {
        _scores = scores ?? Array.Empty<ClassScoreItem>();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        if (_scores.Count == 0)
        {
            using var emptyBrush = new SolidBrush(UITheme.TextSecondary);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(
                "Görüntü seçildiğinde tüm kategorilerin olasılık dağılımı burada gösterilir.",
                UITheme.BodyFont,
                emptyBrush,
                ClientRectangle,
                sf);
            return;
        }

        int paddingX = 10;
        int topY = 8;
        int availableHeight = Math.Max(60, Height - 14);
        int rowHeight = Math.Min(36, availableHeight / Math.Max(1, _scores.Count));
        int barStartX = Math.Min(175, Math.Max(120, Width / 3));
        int pctWidth = 68;
        int maxBarWidth = Math.Max(40, Width - barStartX - pctWidth - paddingX * 2);

        using var labelFont = new Font("Segoe UI Semibold", 9f, FontStyle.Bold);
        using var regularFont = new Font("Segoe UI", 8.8f, FontStyle.Regular);
        using var trackBrush = new SolidBrush(Color.FromArgb(241, 245, 249));
        using var textBrush = new SolidBrush(UITheme.TextPrimary);
        using var subBrush = new SolidBrush(UITheme.TextSecondary);

        for (int i = 0; i < _scores.Count; i++)
        {
            ClassScoreItem item = _scores[i];
            int y = topY + i * rowHeight;
            if (y + 18 > Height)
            {
                break;
            }

            bool isTop = i == 0;
            CategoryMetadata meta = CategoryMetadata.Resolve(item.CategoryKey);

            // Sınıf etiketi
            var labelRect = new RectangleF(paddingX, y, barStartX - paddingX - 6, rowHeight - 2);
            var labelFormat = new StringFormat
            {
                LineAlignment = StringAlignment.Center,
                Trimming = StringTrimming.EllipsisCharacter,
                FormatFlags = StringFormatFlags.NoWrap
            };
            g.DrawString(
                $"{item.Rank}. {item.DisplayName}",
                isTop ? labelFont : regularFont,
                isTop ? textBrush : subBrush,
                labelRect,
                labelFormat);

            // Arka plan çubuğu
            int barHeight = Math.Max(12, rowHeight - 14);
            int barY = y + (rowHeight - barHeight) / 2;
            var trackRect = new Rectangle(barStartX, barY, maxBarWidth, barHeight);
            g.FillRectangle(trackBrush, trackRect);

            // Doluluk çubuğu
            int fillW = (int)Math.Round(maxBarWidth * Math.Clamp(item.Probability, 0f, 1f));
            if (fillW > 0)
            {
                Color barColor = isTop ? meta.AccentColor : Color.FromArgb(148, 163, 184);
                using var fillBrush = new SolidBrush(barColor);
                g.FillRectangle(fillBrush, new Rectangle(barStartX, barY, Math.Max(3, fillW), barHeight));
            }

            // Yüzde değeri
            var pctRect = new RectangleF(barStartX + maxBarWidth + 6, y, pctWidth, rowHeight - 2);
            var pctFormat = new StringFormat
            {
                Alignment = StringAlignment.Far,
                LineAlignment = StringAlignment.Center
            };
            g.DrawString(
                item.FormattedPercentage,
                isTop ? labelFont : regularFont,
                isTop ? textBrush : subBrush,
                pctRect,
                pctFormat);
        }
    }
}
