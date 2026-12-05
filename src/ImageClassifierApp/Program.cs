using ImageClassifierApp.Forms;

namespace ImageClassifierApp;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        if (args.Any(a => string.Equals(a, "--prepare-assets", StringComparison.OrdinalIgnoreCase)))
        {
            return AssetBootstrapper.RunHeadlessBootstrap();
        }

        Application.Run(new MainForm());
        return 0;
    }
}
