namespace Ymh219.Translator;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
        Application.Run(new MainForm(new CeviriServisi(http)));
    }
}
