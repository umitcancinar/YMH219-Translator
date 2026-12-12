namespace Ymh219.Translator;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new Form { Text = "Çok Dilli Çeviri" });
    }
}
