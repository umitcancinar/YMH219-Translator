using System.Drawing.Imaging;
using System.Net;
using System.Text;

namespace Ymh219.Translator.Smoke;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string klasor = args.Length == 1 ? args[0] : "TestResults";
        using var sunucu = new DenemeSunucusu();
        using var istemci = new HttpClient(sunucu) { Timeout = TimeSpan.FromSeconds(8) };
        using var form = new MainForm(new CeviriServisi(istemci));
        int cikisKodu = 1;

        form.Shown += async (_, _) =>
        {
            try
            {
                await FormuDeneAsync(form, sunucu, klasor);
                Console.WriteLine("Windows Forms kontrolleri geçti.");
                cikisKodu = 0;
            }
            catch (Exception hata)
            {
                Console.Error.WriteLine(hata);
            }
            finally
            {
                form.Close();
            }
        };

        Application.Run(form);
        return cikisKodu;
    }

    private static async Task FormuDeneAsync(MainForm form, DenemeSunucusu sunucu, string klasor)
    {
        var cevir = Kontrol<Button>(form, "Cevir");
        var degistir = Kontrol<Button>(form, "DilleriDegistir");
        var kopyala = Kontrol<Button>(form, "Kopyala");
        var girdi = Kontrol<TextBox>(form, "KaynakMetin");
        var cikti = Kontrol<TextBox>(form, "CeviriMetni");
        var durum = Kontrol<Label>(form, "Durum");
        var kaynak = Kontrol<ComboBox>(form, "KaynakDil");
        var hedef = Kontrol<ComboBox>(form, "HedefDil");

        cevir.PerformClick();
        Dogrula(durum.Text.Contains("metni yazın") && sunucu.IstekSayisi == 0, "Boş metin");

        girdi.Text = "Günaydın! & iyi çalışmalar.";
        hedef.SelectedIndex = kaynak.SelectedIndex;
        cevir.PerformClick();
        Dogrula(durum.Text.Contains("farklı olmalı") && sunucu.IstekSayisi == 0, "Aynı dil çifti");
        hedef.SelectedIndex = 1;

        girdi.Text = new string('ş', 251);
        cevir.PerformClick();
        Dogrula(durum.Text.Contains("500 UTF-8 bayt") && sunucu.IstekSayisi == 0, "UTF-8 boyut sınırı");

        girdi.Text = "Günaydın! & iyi çalışmalar.";
        var bekleyenYanit = new TaskCompletionSource<HttpResponseMessage>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        sunucu.Yanit = () => bekleyenYanit.Task;
        cevir.PerformClick();
        await Task.Yield();
        Dogrula(!cevir.Enabled && girdi.ReadOnly && durum.Text.Contains("bekleniyor"), "Asenkron bekleme");
        Dogrula(sunucu.SonSorgu == "?q=Günaydın! & iyi çalışmalar.&langpair=tr|en", "İstek dil çifti ve kodlama");

        bekleyenYanit.SetResult(JsonYaniti("""
            {"responseStatus":"200","responseData":{"translatedText":"Good morning! &amp; have a good day at work."}}
            """));
        await TamamlanmasiniBekleAsync(cevir);
        Dogrula(cikti.Text == "Good morning! & have a good day at work." && kopyala.Enabled
               && durum.Text.Contains("tamamlandı"), "Başarılı çeviri ve HTML çözümleme");

        Directory.CreateDirectory(klasor);
        GoruntuAl(form, Path.Combine(klasor, "01-basarili-ceviri.png"));

        Size eskiBoyut = form.Size;
        form.Size = form.MinimumSize;
        form.PerformLayout();
        Rectangle dugmeSiniri = form.RectangleToClient(cevir.RectangleToScreen(cevir.ClientRectangle));
        Dogrula(form.ClientRectangle.Contains(dugmeSiniri), "En dar pencerede işlem düğmeleri");
        form.Size = eskiBoyut;

        degistir.PerformClick();
        Dogrula(kaynak.SelectedIndex == 1 && hedef.SelectedIndex == 0
                && girdi.Text.StartsWith("Good morning!") && cikti.TextLength == 0 && !kopyala.Enabled,
                "Dil değiştirme");

        sunucu.Yanit = () => Task.FromResult(JsonYaniti("bozuk-json"));
        cevir.PerformClick();
        await TamamlanmasiniBekleAsync(cevir);
        Dogrula(durum.Text.Contains("yanıtı okunamadı"), "Geçersiz JSON");

        sunucu.Yanit = () => Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests));
        cevir.PerformClick();
        await TamamlanmasiniBekleAsync(cevir);
        Dogrula(durum.Text.Contains("istek sınırına ulaşıldı"), "İstek kotası");

        sunucu.Yanit = () => Task.FromException<HttpResponseMessage>(new HttpRequestException("Bağlantı yok"));
        cevir.PerformClick();
        await TamamlanmasiniBekleAsync(cevir);
        Dogrula(form.Visible && !girdi.ReadOnly && cikti.TextLength == 0
                && durum.Text.Contains("İnternet bağlantınızı kontrol edin"), "Ağ hatası ve yeniden deneme");
        GoruntuAl(form, Path.Combine(klasor, "02-baglanti-hatasi.png"));
    }

    private static async Task TamamlanmasiniBekleAsync(Button dugme)
    {
        using var sure = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!dugme.Enabled)
            await Task.Delay(20, sure.Token);
    }

    private static T Kontrol<T>(Form form, string ad) where T : Control =>
        (T)form.Controls.Find(ad, searchAllChildren: true).Single();

    private static void Dogrula(bool kosul, string mesaj)
    {
        if (!kosul)
            throw new InvalidOperationException(mesaj);
        Console.WriteLine($"Geçti — {mesaj}");
    }

    private static HttpResponseMessage JsonYaniti(string icerik) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(icerik, Encoding.UTF8, "application/json")
    };

    private static void GoruntuAl(Form form, string yol)
    {
        form.Update();
        using var goruntu = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(goruntu, new Rectangle(Point.Empty, form.Size));
        goruntu.Save(yol, ImageFormat.Png);
    }

    private sealed class DenemeSunucusu : HttpMessageHandler
    {
        internal string? SonSorgu { get; private set; }
        internal int IstekSayisi { get; private set; }
        internal Func<Task<HttpResponseMessage>>? Yanit { get; set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            IstekSayisi++;
            SonSorgu = Uri.UnescapeDataString(request.RequestUri!.Query);
            return Yanit!().WaitAsync(token);
        }
    }
}
