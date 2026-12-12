# YMH219-Translator

Kaynak ve hedef dili seçerek kısa metinleri çevirmeye yarayan bir Windows Forms uygulaması. Çeviri isteği devam ederken pencere yanıt vermeye devam eder. Sonuç ve hata mesajları aynı ekranda gösterilir.

## Kullanılan teknolojiler

- C#, .NET 8 ve Windows Forms
- HTTP istekleri için HttpClient ve async/await
- JSON yanıtını okumak için System.Text.Json
- Ücretsiz ve API anahtarı gerektirmeyen MyMemory çeviri servisi. [API belgeleri](https://mymemory.translated.net/doc/spec.php)

Projenin ek NuGet paketine ihtiyacı yok.

## Kurulum ve çalıştırma

1. Windows üzerinde Visual Studio 2022 17.8 veya üzerini ve **.NET masaüstü geliştirme** iş yükünü kurun. .NET 8 SDK bileşeninin seçili olduğundan emin olun.
2. Depoyu klonlayın ve YMH219-Translator.sln dosyasını açın.
3. YMH219-Translator projesini başlangıç projesi olarak seçip F5 tuşuna basın.
4. Örneğin kaynak dili Türkçe, hedef dili İngilizce seçin, **Günaydın** yazıp **Çevir** düğmesine basın.

Windows terminalinden de çalıştırabilirsiniz.

~~~
git clone https://github.com/umitcancinar/YMH219-Translator.git
cd YMH219-Translator
dotnet run --project YMH219-Translator.csproj
~~~

## Temel özellikler

- Dokuz dil arasından kaynak ve hedef dil seçme
- Metnin UTF-8 bayt sayısını görme, boş metin ve aynı dil seçimi için girdi kontrolü
- İstek sürerken durum mesajı ve yinelenen istekleri engelleme
- Tamamlanan çeviriyi kopyalama veya dilleri yer değiştirip sonucu yeni girdi olarak kullanma
- Ağ, zaman aşımı, servis kotası ve okunamayan JSON durumlarında kullanıcıya anlaşılır geri bildirim

## Ekran görüntüleri

Görüntüler Windows üzerinde çalışan uygulamadan alındı. Tekrar üretilebilirlik için başarılı yanıt ve bağlantı kesintisi Windows kontrolünde HTTP katmanında oluşturuldu.

**Başarılı Türkçe → İngilizce çeviri**

![Türkçe girdinin İngilizce çevirisi ve işlem durumu](docs/screenshots/01-basarili-ceviri.png)

**Bağlantı hatası**

![Ağ hatası mesajı ve yeniden kullanılabilir çeviri düğmesi](docs/screenshots/02-baglanti-hatasi.png)

## Kodun yapısı ve doğrulama

MainForm dil seçimlerini, metin alanlarını ve arayüz durumunu yönetir. CeviriServisi metni doğrular, MyMemory isteğini oluşturur ve JSON içinden responseData.translatedText değerini okur. Tek bir HttpClient örneği kullanılır ve form kapandığında bekleyen istek iptal edilir.

Windows doğrulaması boş girdi, aynı dil, UTF-8 sınırı, asenkron bekleme, başarılı çeviri, dil değiştirme, geçersiz JSON, kota ve ağ hatası akışlarını çalıştırır. Yerelde çalıştırmak için aşağıdaki komutu kullanabilirsiniz.

~~~
dotnet run --project tests/YMH219.Translator.Smoke -- TestResults
~~~

## Sınırlamalar

- Çeviri internet bağlantısı gerektirir. Girilen metin MyMemory’ye gönderilir.
- MyMemory istek başına en fazla 500 UTF-8 bayt kabul eder. Ücretsiz kullanım kotası servis tarafından uygulanır. [MyMemory kullanım sınırları](https://mymemory.translated.net/doc/usagelimits.php)
- Kaynak dil elle seçilir. Uygulama çeviri geçmişi tutmaz.

## Öğrenci

Ümitcan Çınar · 250541009
