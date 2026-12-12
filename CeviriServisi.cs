using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ymh219.Translator;

internal sealed class CeviriServisi(HttpClient istemci)
{
    internal const int BaytSiniri = 500;

    internal static int MetinBoyutu(string metin) => Encoding.UTF8.GetByteCount(metin.Trim());

    internal async Task<string> CevirAsync(
        string metin, string kaynakDil, string hedefDil, CancellationToken iptal)
    {
        metin = metin.Trim();
        if (metin.Length == 0)
            throw new CeviriHatasi("Çevirmek istediğiniz metni yazın.");

        if (kaynakDil == hedefDil)
            throw new CeviriHatasi("Kaynak dil ve hedef dil farklı olmalı.");

        if (MetinBoyutu(metin) > BaytSiniri)
            throw new CeviriHatasi($"Metin en fazla {BaytSiniri} UTF-8 bayt olabilir.");

        string sorgu = Uri.EscapeDataString(metin);
        string dilCifti = Uri.EscapeDataString($"{kaynakDil}|{hedefDil}");
        string adres = $"https://api.mymemory.translated.net/get?q={sorgu}&langpair={dilCifti}";

        try
        {
            using HttpResponseMessage yanit = await istemci.GetAsync(adres, iptal);
            if (yanit.StatusCode == HttpStatusCode.TooManyRequests)
                throw new CeviriHatasi("MyMemory istek sınırına ulaşıldı. Daha sonra tekrar deneyin.");

            if (!yanit.IsSuccessStatusCode)
                throw new CeviriHatasi("Çeviri servisi isteği tamamlayamadı. Daha sonra tekrar deneyin.");

            await using Stream akim = await yanit.Content.ReadAsStreamAsync(iptal);
            ApiYaniti? veri = await JsonSerializer.DeserializeAsync<ApiYaniti>(akim, cancellationToken: iptal);
            if (veri?.KotaDoldu == true || veri?.Durum == 429)
                throw new CeviriHatasi("MyMemory istek sınırına ulaşıldı. Daha sonra tekrar deneyin.");

            if (veri?.Durum != 200)
                throw new CeviriHatasi("Çeviri servisi bu isteğe yanıt veremedi. Dil seçimini kontrol edin.");

            string? ceviri = WebUtility.HtmlDecode(veri.Veri?.Ceviri);
            return !string.IsNullOrWhiteSpace(ceviri)
                ? ceviri
                : throw new CeviriHatasi("Servis boş bir çeviri döndürdü.");
        }
        catch (HttpRequestException hata)
        {
            throw new CeviriHatasi("Çeviri servisine ulaşılamadı. İnternet bağlantınızı kontrol edin.", hata);
        }
        catch (OperationCanceledException hata) when (!iptal.IsCancellationRequested)
        {
            throw new CeviriHatasi("İstek zaman aşımına uğradı. Tekrar deneyin.", hata);
        }
        catch (JsonException hata)
        {
            throw new CeviriHatasi("Çeviri servisinin yanıtı okunamadı. Tekrar deneyin.", hata);
        }
    }

    private sealed record ApiYaniti(
        [property: JsonPropertyName("responseStatus")]
        [property: JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)] int? Durum,
        [property: JsonPropertyName("quotaFinished")] bool KotaDoldu,
        [property: JsonPropertyName("responseData")] CeviriVerisi? Veri);

    private sealed record CeviriVerisi(
        [property: JsonPropertyName("translatedText")] string? Ceviri);
}

internal sealed class CeviriHatasi(string mesaj, Exception? neden = null) : Exception(mesaj, neden);
