namespace ImageClassifierApp.Services;

/// <summary>
/// Uygulamanın hem Visual Studio (bin/Debug) hem de dotnet CLI üzerinden çalıştırıldığında
/// kök dizindeki model, veri seti ve örnek görüntü klasörlerini doğru bulmasını sağlar.
/// </summary>
public static class ProjectPaths
{
    private static string? _cachedRoot;

    public static string RepositoryRoot
    {
        get
        {
            if (_cachedRoot is not null)
            {
                return _cachedRoot;
            }

            var current = new DirectoryInfo(AppContext.BaseDirectory);
            while (current is not null)
            {
                if (File.Exists(Path.Combine(current.FullName, "YMH219-ImageClassifier.sln")))
                {
                    _cachedRoot = current.FullName;
                    return _cachedRoot;
                }

                current = current.Parent;
            }

            _cachedRoot = AppContext.BaseDirectory;
            return _cachedRoot;
        }
    }

    public static string DatasetDirectory => Path.Combine(RepositoryRoot, "dataset");
    public static string SamplesDirectory => Path.Combine(RepositoryRoot, "samples");
    public static string ModelsDirectory => Path.Combine(RepositoryRoot, "models");
    public static string DefaultModelFilePath => Path.Combine(ModelsDirectory, "image_classifier_model.zip");
    public static string ScreenshotsDirectory => Path.Combine(RepositoryRoot, "screenshots");
}
