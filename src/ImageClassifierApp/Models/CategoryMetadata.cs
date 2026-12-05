namespace ImageClassifierApp.Models;

/// <summary>
/// Sınıf etiketlerini okunabilir Türkçe başlık, açıklama ve vurgu renkleriyle eşleştirir.
/// Kullanıcı özel bir klasör setiyle eğitim yaptığında da dinamik başlık üretir.
/// </summary>
public sealed record CategoryMetadata(
    string Key,
    string DisplayName,
    string Description,
    Color AccentColor)
{
    private static readonly Dictionary<string, CategoryMetadata> KnownCategories =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["Orman"] = new(
                "Orman",
                "🌲 Orman & Doğa",
                "Yeşil bitki örtüsü, ağaçlık alan ve doğa manzarası",
                Color.FromArgb(22, 163, 74)),
            ["Deniz"] = new(
                "Deniz",
                "🌊 Deniz & Sahil",
                "Açık su kütlesi, okyanus, dalga ve kıyı manzarası",
                Color.FromArgb(2, 132, 199)),
            ["Gunbatimi"] = new(
                "Gunbatimi",
                "🌅 Gün Batımı",
                "Kızıl-turuncu ufuk çizgisi ve alacakaranlık gökyüzü",
                Color.FromArgb(234, 88, 12)),
            ["KarliDoga"] = new(
                "KarliDoga",
                "❄️ Karlı Manzara",
                "Kar örtüsü, buzlu dağlar ve kış doğa görünümü",
                Color.FromArgb(71, 85, 105)),
            ["GeceSehri"] = new(
                "GeceSehri",
                "🌃 Gece & Şehir",
                "Karanlık gökyüzü altında aydınlatılmış şehir silüeti",
                Color.FromArgb(109, 40, 217))
        };

    public static CategoryMetadata Resolve(string rawKey)
    {
        if (string.IsNullOrWhiteSpace(rawKey))
        {
            return new CategoryMetadata("Bilinmiyor", "Bilinmiyor", "Tanımsız kategori", Color.Gray);
        }

        if (KnownCategories.TryGetValue(rawKey.Trim(), out CategoryMetadata? found))
        {
            return found;
        }

        return new CategoryMetadata(
            rawKey.Trim(),
            $"🏷️ {rawKey.Trim()}",
            $"Özel veri seti kategorisi ({rawKey.Trim()})",
            Color.FromArgb(37, 99, 235));
    }
}
