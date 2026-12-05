using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ImageClassifierApp.Services;

/// <summary>
/// ML.NET model eğitimi ve test senaryoları için 5 farklı doğa/ortam kategorisinde
/// (Orman, Deniz, Gunbatimi, KarliDoga, GeceSehri) çeşitlendirilmiş sentetik manzara görüntüleri üretir.
/// </summary>
public static class SampleDatasetGenerator
{
    private const int ImageSize = 224;

    public static readonly string[] DefaultCategories =
    [
        "Orman",
        "Deniz",
        "Gunbatimi",
        "KarliDoga",
        "GeceSehri"
    ];

    /// <summary>
    /// Eğitim veri seti klasörünü (5 kategori x imagesPerCategory adet görüntü) ve
    /// bağımsız test örneklerini (samples/) oluşturur.
    /// </summary>
    public static void EnsureDatasetAndSamples(
        string datasetRoot,
        string samplesRoot,
        int imagesPerCategory = 32,
        bool forceRegenerate = false)
    {
        Directory.CreateDirectory(datasetRoot);
        Directory.CreateDirectory(samplesRoot);

        for (int cIdx = 0; cIdx < DefaultCategories.Length; cIdx++)
        {
            string category = DefaultCategories[cIdx];
            string categoryDir = Path.Combine(datasetRoot, category);
            Directory.CreateDirectory(categoryDir);

            int existingCount = Directory.GetFiles(categoryDir, "*.jpg").Length
                              + Directory.GetFiles(categoryDir, "*.png").Length;

            if (forceRegenerate || existingCount < imagesPerCategory)
            {
                for (int i = 1; i <= imagesPerCategory; i++)
                {
                    string filePath = Path.Combine(categoryDir, $"{category.ToLowerInvariant()}_{i:D2}.jpg");
                    int seed = (cIdx + 1) * 10000 + i * 137;
                    using Bitmap bmp = RenderScene(category, new Random(seed));
                    SaveJpeg(bmp, filePath, quality: 92L);
                }
            }

            // Her kategori için bağımsız (farklı tohumlu) 2 test görüntüsü üret
            for (int s = 1; s <= 2; s++)
            {
                string samplePath = Path.Combine(samplesRoot, $"test_{cIdx + 1:D2}_{category.ToLowerInvariant()}_{s}.jpg");
                if (forceRegenerate || !File.Exists(samplePath))
                {
                    int testSeed = 900000 + (cIdx + 1) * 5000 + s * 791;
                    using Bitmap sampleBmp = RenderScene(category, new Random(testSeed));
                    SaveJpeg(sampleBmp, samplePath, quality: 94L);
                }
            }
        }
    }

    private static Bitmap RenderScene(string category, Random rng)
    {
        var bmp = new Bitmap(ImageSize, ImageSize, PixelFormat.Format24bppRgb);
        using Graphics g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        switch (category)
        {
            case "Orman":
                DrawForestScene(g, rng);
                break;
            case "Deniz":
                DrawSeaScene(g, rng);
                break;
            case "Gunbatimi":
                DrawSunsetScene(g, rng);
                break;
            case "KarliDoga":
                DrawSnowScene(g, rng);
                break;
            case "GeceSehri":
                DrawNightCityScene(g, rng);
                break;
        }

        AddSubtleTextureNoise(bmp, rng, amplitude: 6);
        return bmp;
    }

    private static void DrawForestScene(Graphics g, Random rng)
    {
        int horizonY = rng.Next(75, 110);
        Color skyTop = Color.FromArgb(rng.Next(110, 150), rng.Next(185, 215), rng.Next(135, 175));
        Color skyBot = Color.FromArgb(rng.Next(165, 200), rng.Next(220, 242), rng.Next(175, 205));
        using (var skyBrush = new LinearGradientBrush(new Rectangle(0, 0, ImageSize, horizonY + 10), skyTop, skyBot, 90f))
        {
            g.FillRectangle(skyBrush, 0, 0, ImageSize, horizonY + 10);
        }

        // Uzak yeşil tepeler
        Color hillColor = Color.FromArgb(rng.Next(45, 75), rng.Next(115, 150), rng.Next(50, 80));
        using (var hillBrush = new SolidBrush(hillColor))
        {
            Point[] hills =
            [
                new(0, horizonY + 25),
                new(55, horizonY - rng.Next(10, 28)),
                new(125, horizonY + rng.Next(-5, 12)),
                new(185, horizonY - rng.Next(12, 30)),
                new(ImageSize, horizonY + 15),
                new(ImageSize, ImageSize),
                new(0, ImageSize)
            ];
            g.FillPolygon(hillBrush, hills);
        }

        // Çimenlik zemin
        Color groundTop = Color.FromArgb(rng.Next(34, 62), rng.Next(125, 165), rng.Next(38, 68));
        Color groundBot = Color.FromArgb(rng.Next(20, 42), rng.Next(85, 120), rng.Next(24, 48));
        using (var groundBrush = new LinearGradientBrush(
            new Rectangle(0, horizonY, ImageSize, ImageSize - horizonY), groundTop, groundBot, 90f))
        {
            g.FillRectangle(groundBrush, 0, horizonY + 12, ImageSize, ImageSize - horizonY);
        }

        // Çam ve yapraklı ağaçlar
        int treeCount = rng.Next(9, 16);
        for (int i = 0; i < treeCount; i++)
        {
            int x = rng.Next(8, ImageSize - 12);
            int baseY = rng.Next(horizonY + 20, ImageSize - 8);
            int height = rng.Next(48, 95);
            int width = rng.Next(26, 46);

            using var trunkBrush = new SolidBrush(Color.FromArgb(rng.Next(75, 105), rng.Next(48, 68), rng.Next(25, 40)));
            g.FillRectangle(trunkBrush, x - 3, baseY - 14, 7, 16);

            Color foliage = Color.FromArgb(rng.Next(18, 55), rng.Next(105, 175), rng.Next(28, 65));
            using var treeBrush = new SolidBrush(foliage);
            for (int layer = 0; layer < 3; layer++)
            {
                int layerTop = baseY - height + layer * (height / 4);
                int layerBottom = baseY - 10 - (2 - layer) * (height / 6);
                int halfW = (width / 2) - layer * 2 + 4;
                Point[] tri =
                [
                    new(x, layerTop),
                    new(x - halfW, layerBottom),
                    new(x + halfW, layerBottom)
                ];
                g.FillPolygon(treeBrush, tri);
            }
        }
    }

    private static void DrawSeaScene(Graphics g, Random rng)
    {
        int horizonY = rng.Next(82, 118);
        Color skyTop = Color.FromArgb(rng.Next(55, 95), rng.Next(155, 195), rng.Next(230, 255));
        Color skyBot = Color.FromArgb(rng.Next(165, 205), rng.Next(220, 245), rng.Next(245, 255));
        using (var skyBrush = new LinearGradientBrush(new Rectangle(0, 0, ImageSize, horizonY + 4), skyTop, skyBot, 90f))
        {
            g.FillRectangle(skyBrush, 0, 0, ImageSize, horizonY + 4);
        }

        // Bulutlar
        int cloudCount = rng.Next(2, 5);
        using (var cloudBrush = new SolidBrush(Color.FromArgb(215, 250, 253, 255)))
        {
            for (int c = 0; c < cloudCount; c++)
            {
                int cx = rng.Next(15, ImageSize - 55);
                int cy = rng.Next(15, horizonY - 28);
                g.FillEllipse(cloudBrush, cx, cy, rng.Next(36, 58), rng.Next(14, 22));
                g.FillEllipse(cloudBrush, cx + 14, cy - 6, rng.Next(28, 44), rng.Next(16, 24));
            }
        }

        // Deniz kütlesi
        Color seaTop = Color.FromArgb(rng.Next(0, 28), rng.Next(110, 155), rng.Next(185, 230));
        Color seaBot = Color.FromArgb(rng.Next(0, 20), rng.Next(55, 95), rng.Next(135, 185));
        using (var seaBrush = new LinearGradientBrush(
            new Rectangle(0, horizonY, ImageSize, ImageSize - horizonY), seaTop, seaBot, 90f))
        {
            g.FillRectangle(seaBrush, 0, horizonY, ImageSize, ImageSize - horizonY);
        }

        // Köpüklü dalga çizgileri
        using var wavePen = new Pen(Color.FromArgb(155, 215, 245, 255), 2f);
        int waveRows = rng.Next(8, 14);
        for (int w = 0; w < waveRows; w++)
        {
            int wy = rng.Next(horizonY + 8, ImageSize - 8);
            int wx = rng.Next(5, ImageSize - 45);
            int wlen = rng.Next(22, 52);
            g.DrawArc(wavePen, wx, wy, wlen, 7, 180, 180);
        }
    }

    private static void DrawSunsetScene(Graphics g, Random rng)
    {
        int horizonY = rng.Next(125, 160);
        using (var skyBrush = new LinearGradientBrush(
            new Rectangle(0, 0, ImageSize, horizonY + 8),
            Color.FromArgb(rng.Next(120, 165), rng.Next(25, 55), rng.Next(65, 105)),
            Color.FromArgb(rng.Next(240, 255), rng.Next(135, 175), rng.Next(25, 65)),
            90f))
        {
            g.FillRectangle(skyBrush, 0, 0, ImageSize, horizonY + 8);
        }

        // Güneş diski ve parıltısı
        int sunRadius = rng.Next(22, 36);
        int sunX = rng.Next(45, ImageSize - 45 - sunRadius);
        int sunY = horizonY - sunRadius - rng.Next(-8, 22);
        using (var glowBrush = new SolidBrush(Color.FromArgb(85, 255, 215, 90)))
        {
            g.FillEllipse(glowBrush, sunX - 14, sunY - 14, sunRadius * 2 + 28, sunRadius * 2 + 28);
        }
        using (var sunBrush = new SolidBrush(Color.FromArgb(255, rng.Next(225, 250), rng.Next(95, 150))))
        {
            g.FillEllipse(sunBrush, sunX, sunY, sunRadius * 2, sunRadius * 2);
        }

        // Koyu silüet ufuk ve yansıma
        Color silColor = Color.FromArgb(rng.Next(35, 60), rng.Next(15, 30), rng.Next(25, 45));
        using var silBrush = new SolidBrush(silColor);
        Point[] ridge =
        [
            new(0, horizonY),
            new(60, horizonY - rng.Next(6, 20)),
            new(130, horizonY - rng.Next(2, 16)),
            new(190, horizonY - rng.Next(8, 22)),
            new(ImageSize, horizonY),
            new(ImageSize, ImageSize),
            new(0, ImageSize)
        ];
        g.FillPolygon(silBrush, ridge);

        // Sıcak turuncu yansıma çizgileri
        using var reflPen = new Pen(Color.FromArgb(140, 255, 160, 60), 2f);
        for (int r = 0; r < 5; r++)
        {
            int ry = horizonY + 10 + r * 9;
            if (ry < ImageSize - 4)
            {
                g.DrawLine(reflPen, sunX + 6, ry, sunX + sunRadius * 2 - 6, ry);
            }
        }
    }

    private static void DrawSnowScene(Graphics g, Random rng)
    {
        int horizonY = rng.Next(95, 128);
        Color skyTop = Color.FromArgb(rng.Next(185, 212), rng.Next(205, 228), rng.Next(228, 246));
        Color skyBot = Color.FromArgb(rng.Next(228, 245), rng.Next(236, 248), rng.Next(245, 255));
        using (var skyBrush = new LinearGradientBrush(new Rectangle(0, 0, ImageSize, horizonY + 10), skyTop, skyBot, 90f))
        {
            g.FillRectangle(skyBrush, 0, 0, ImageSize, horizonY + 10);
        }

        // Karlı dağ zirveleri
        for (int m = 0; m < 3; m++)
        {
            int peakX = 35 + m * 75 + rng.Next(-15, 15);
            int peakY = rng.Next(38, 72);
            Point[] mtn =
            [
                new(peakX, peakY),
                new(peakX - rng.Next(55, 80), horizonY + 18),
                new(peakX + rng.Next(55, 80), horizonY + 18)
            ];
            using var mtnBrush = new SolidBrush(Color.FromArgb(rng.Next(165, 195), rng.Next(182, 210), rng.Next(205, 230)));
            g.FillPolygon(mtnBrush, mtn);

            Point[] cap =
            [
                new(peakX, peakY),
                new(peakX - 22, peakY + 26),
                new(peakX + 22, peakY + 26)
            ];
            using var capBrush = new SolidBrush(Color.FromArgb(248, 252, 255));
            g.FillPolygon(capBrush, cap);
        }

        // Beyaz kar örtüsü
        using (var snowBrush = new LinearGradientBrush(
            new Rectangle(0, horizonY, ImageSize, ImageSize - horizonY),
            Color.FromArgb(242, 247, 253),
            Color.FromArgb(218, 230, 244),
            90f))
        {
            g.FillRectangle(snowBrush, 0, horizonY + 8, ImageSize, ImageSize - horizonY);
        }

        // Düşen kar taneleri
        using var flakeBrush = new SolidBrush(Color.White);
        int flakes = rng.Next(28, 50);
        for (int f = 0; f < flakes; f++)
        {
            int fx = rng.Next(4, ImageSize - 6);
            int fy = rng.Next(4, ImageSize - 6);
            int sz = rng.Next(2, 5);
            g.FillEllipse(flakeBrush, fx, fy, sz, sz);
        }
    }

    private static void DrawNightCityScene(Graphics g, Random rng)
    {
        using (var nightBrush = new LinearGradientBrush(
            new Rectangle(0, 0, ImageSize, ImageSize),
            Color.FromArgb(rng.Next(8, 20), rng.Next(10, 26), rng.Next(32, 58)),
            Color.FromArgb(rng.Next(20, 38), rng.Next(24, 44), rng.Next(58, 90)),
            90f))
        {
            g.FillRectangle(nightBrush, 0, 0, ImageSize, ImageSize);
        }

        // Yıldızlar ve ay
        using var starBrush = new SolidBrush(Color.FromArgb(220, 245, 248, 255));
        for (int s = 0; s < rng.Next(20, 40); s++)
        {
            g.FillRectangle(starBrush, rng.Next(4, ImageSize - 4), rng.Next(4, 95), 2, 2);
        }

        int moonX = rng.Next(24, ImageSize - 52);
        int moonY = rng.Next(16, 48);
        using (var moonBrush = new SolidBrush(Color.FromArgb(245, 245, 220)))
        {
            g.FillEllipse(moonBrush, moonX, moonY, 22, 22);
        }

        // Gökdelenler ve ışıklı pencereler
        int x = 4;
        while (x < ImageSize - 10)
        {
            int bw = rng.Next(22, 38);
            int bh = rng.Next(75, 142);
            int by = ImageSize - bh;

            using var bldgBrush = new SolidBrush(Color.FromArgb(rng.Next(14, 28), rng.Next(18, 34), rng.Next(32, 52)));
            g.FillRectangle(bldgBrush, x, by, bw, bh);

            for (int wy = by + 8; wy < ImageSize - 10; wy += 10)
            {
                for (int wx = x + 4; wx < x + bw - 6; wx += 7)
                {
                    if (rng.NextDouble() < 0.62)
                    {
                        Color winColor = rng.NextDouble() < 0.78
                            ? Color.FromArgb(255, rng.Next(215, 248), rng.Next(110, 175))
                            : Color.FromArgb(140, 225, 255);
                        using var winBrush = new SolidBrush(winColor);
                        g.FillRectangle(winBrush, wx, wy, 4, 6);
                    }
                }
            }

            x += bw + rng.Next(2, 6);
        }
    }

    private static void AddSubtleTextureNoise(Bitmap bmp, Random rng, int amplitude)
    {
        var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
        BitmapData data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format24bppRgb);
        try
        {
            int byteCount = Math.Abs(data.Stride) * bmp.Height;
            byte[] pixels = new byte[byteCount];
            System.Runtime.InteropServices.Marshal.Copy(data.Scan0, pixels, 0, byteCount);

            for (int i = 0; i < byteCount; i++)
            {
                int delta = rng.Next(-amplitude, amplitude + 1);
                pixels[i] = (byte)Math.Clamp(pixels[i] + delta, 0, 255);
            }

            System.Runtime.InteropServices.Marshal.Copy(pixels, 0, data.Scan0, byteCount);
        }
        finally
        {
            bmp.UnlockBits(data);
        }
    }

    private static void SaveJpeg(Bitmap bmp, string filePath, long quality)
    {
        ImageCodecInfo? jpgEncoder = ImageCodecInfo.GetImageEncoders()
            .FirstOrDefault(codec => codec.FormatID == ImageFormat.Jpeg.Guid);

        if (jpgEncoder is null)
        {
            bmp.Save(filePath, ImageFormat.Jpeg);
            return;
        }

        using var encoderParams = new EncoderParameters(1);
        encoderParams.Param[0] = new EncoderParameter(Encoder.Quality, quality);
        bmp.Save(filePath, jpgEncoder, encoderParams);
    }
}
