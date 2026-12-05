namespace ImageClassifierApp.Models;

/// <summary>
/// Uygulamanın anlık çalışma durumunu temsil eder.
/// </summary>
public enum AppStatus
{
    Ready,
    Predicting,
    BatchRunning,
    Training,
    ModelMissing,
    Error
}
