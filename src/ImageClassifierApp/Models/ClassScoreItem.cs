namespace ImageClassifierApp.Models;

/// <summary>
/// Tek bir kategorinin tahmin güven skorunu (olasılık değerini) temsil eder.
/// </summary>
public sealed class ClassScoreItem
{
    public int Rank { get; init; }
    public string CategoryKey { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public float Probability { get; init; }
    public double Percentage => Math.Round(Probability * 100.0, 2);
    public string FormattedPercentage => $"%{Percentage:0.00}";
}
