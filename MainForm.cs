namespace Ymh219.Translator;

internal sealed class MainForm : Form
{
    private static readonly Color Murekkep = Color.FromArgb(30, 41, 59);
    private static readonly Color Soluk = Color.FromArgb(71, 85, 105);
    private static readonly Color Vurgu = Color.FromArgb(29, 78, 137);

    private static readonly Dil[] Diller =
    [
        new("Türkçe", "tr"), new("İngilizce", "en"), new("Almanca", "de"),
        new("Fransızca", "fr"), new("İspanyolca", "es"), new("İtalyanca", "it"),
        new("Portekizce", "pt"), new("Arapça", "ar"), new("Japonca", "ja")
    ];

    private readonly ComboBox kaynakDil = DilKutusu("KaynakDil", "Kaynak dil");
    private readonly ComboBox hedefDil = DilKutusu("HedefDil", "Hedef dil");
    private readonly TextBox kaynakMetin = MetinKutusu("KaynakMetin", "Çevrilecek metin");
    private readonly TextBox ceviriMetni = MetinKutusu("CeviriMetni", "Çeviri sonucu", saltOkunur: true);
    private readonly Label baytSayaci = new() { AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Label durum = new() { Name = "Durum", AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Button dilleriDegistir = new()
    {
        Name = "DilleriDegistir", Text = "Dilleri değiştir", AutoSize = true
    };
    private readonly Button kopyala = new()
    {
        Name = "Kopyala", Text = "Sonucu kopyala", AutoSize = true, Enabled = false
    };
    private readonly Button cevir = new()
    {
        Name = "Cevir",
        Text = "Çevir",
        AutoSize = true,
        Padding = new Padding(17, 4, 17, 4),
        FlatStyle = FlatStyle.Flat,
        BackColor = Vurgu,
        ForeColor = Color.White,
        UseVisualStyleBackColor = false
    };

    private readonly CeviriServisi servis;
    private readonly CancellationTokenSource kapanis = new();

    internal MainForm(CeviriServisi servis)
    {
        this.servis = servis;
        Text = "YMH219 Translator";
        ClientSize = new Size(874, 462);
        MinimumSize = new Size(640, 420);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        Font = new Font("Segoe UI", 10);
        BackColor = Color.FromArgb(245, 248, 252);
        ForeColor = Murekkep;

        kaynakDil.SelectedIndex = 0;
        hedefDil.SelectedIndex = 1;
        kaynakMetin.PlaceholderText = "Metni buraya yazın veya yapıştırın.";
        kaynakMetin.TextChanged += (_, _) =>
        {
            SayaciGuncelle();
            GirdiDegisti();
        };
        kaynakDil.SelectedIndexChanged += (_, _) => GirdiDegisti();
        hedefDil.SelectedIndexChanged += (_, _) => GirdiDegisti();
        cevir.FlatAppearance.BorderSize = 0;
        cevir.Click += async (_, _) => await CevirAsync();
        dilleriDegistir.Click += (_, _) => DilleriDegistir();
        kopyala.Click += (_, _) => SonucuKopyala();

        YerlesimiKur();
        SayaciGuncelle();
        GirdiDegisti();
        ActiveControl = kaynakMetin;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!e.Cancel)
            kapanis.Cancel();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        kapanis.Dispose();
        base.OnFormClosed(e);
    }

    private void YerlesimiKur()
    {
        var izgara = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(22, 16, 22, 14),
            ColumnCount = 2,
            RowCount = 7
        };
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        izgara.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        for (int satir = 0; satir < izgara.RowCount; satir++)
            izgara.RowStyles.Add(satir == 4 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));

        var baslik = new Label
        {
            Text = "Çok Dilli Çeviri",
            Font = new Font(Font.FontFamily, 20, FontStyle.Bold),
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 19)
        };
        izgara.Controls.Add(baslik, 0, 0);
        izgara.SetColumnSpan(baslik, 2);

        izgara.Controls.Add(Etiket("Kaynak dil"), 0, 1);
        izgara.Controls.Add(Etiket("Hedef dil"), 1, 1);
        izgara.Controls.Add(kaynakDil, 0, 2);
        izgara.Controls.Add(hedefDil, 1, 2);
        izgara.Controls.Add(Etiket("Çevrilecek metin"), 0, 3);
        izgara.Controls.Add(Etiket("Çeviri sonucu"), 1, 3);
        izgara.Controls.Add(kaynakMetin, 0, 4);
        izgara.Controls.Add(ceviriMetni, 1, 4);

        var islemler = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Anchor = AnchorStyles.Right,
            WrapContents = false,
            Margin = new Padding(0, 4, 3, 2)
        };
        islemler.Controls.Add(dilleriDegistir);
        islemler.Controls.Add(kopyala);
        islemler.Controls.Add(cevir);

        var altSatir = new TableLayoutPanel
        {
            ColumnCount = 2, RowCount = 1, AutoSize = true, Dock = DockStyle.Fill,
            Margin = Padding.Empty
        };
        altSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        altSatir.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        baytSayaci.Margin = new Padding(0, 7, 6, 4);
        altSatir.Controls.Add(baytSayaci, 0, 0);
        altSatir.Controls.Add(islemler, 1, 0);
        izgara.Controls.Add(altSatir, 0, 5);
        izgara.SetColumnSpan(altSatir, 2);

        durum.Margin = new Padding(0, 9, 0, 1);
        izgara.Controls.Add(durum, 0, 6);
        izgara.SetColumnSpan(durum, 2);
        Controls.Add(izgara);
    }

    private async Task CevirAsync()
    {
        if (!cevir.Enabled || kaynakDil.SelectedItem is not Dil kaynak || hedefDil.SelectedItem is not Dil hedef)
            return;

        ceviriMetni.Clear();
        DurumYaz("MyMemory yanıtı bekleniyor…");
        BeklemeDurumu(true);
        CancellationToken iptal = kapanis.Token;

        try
        {
            string sonuc = await servis.CevirAsync(kaynakMetin.Text, kaynak.Kod, hedef.Kod, iptal);
            if (iptal.IsCancellationRequested)
                return;

            ceviriMetni.Text = sonuc;
            DurumYaz($"{kaynak.Ad} → {hedef.Ad} · Çeviri tamamlandı.", renk: Color.FromArgb(21, 105, 64));
        }
        catch (CeviriHatasi hata)
        {
            if (!iptal.IsCancellationRequested)
                DurumYaz(hata.Message, renk: Color.FromArgb(164, 35, 42));
        }
        catch (OperationCanceledException) when (iptal.IsCancellationRequested)
        {
            // Pencere kapandığı için isteğin sonucu gösterilmez.
        }
        finally
        {
            if (!iptal.IsCancellationRequested)
                BeklemeDurumu(false);
        }
    }

    private void BeklemeDurumu(bool bekliyor)
    {
        cevir.Enabled = !bekliyor;
        dilleriDegistir.Enabled = !bekliyor;
        kopyala.Enabled = !bekliyor && ceviriMetni.TextLength > 0;
        kaynakDil.Enabled = !bekliyor;
        hedefDil.Enabled = !bekliyor;
        kaynakMetin.ReadOnly = bekliyor;
    }

    private void GirdiDegisti()
    {
        ceviriMetni.Clear();
        kopyala.Enabled = false;
        DurumYaz($"{kaynakDil.SelectedItem} → {hedefDil.SelectedItem}");
    }

    private void DilleriDegistir()
    {
        string sonuc = ceviriMetni.Text;
        (kaynakDil.SelectedIndex, hedefDil.SelectedIndex) = (hedefDil.SelectedIndex, kaynakDil.SelectedIndex);
        if (sonuc.Length > 0)
            kaynakMetin.Text = sonuc;
        kaynakMetin.Focus();
    }

    private void SonucuKopyala()
    {
        try
        {
            Clipboard.SetText(ceviriMetni.Text);
            DurumYaz("Çeviri panoya kopyalandı.");
        }
        catch (System.Runtime.InteropServices.ExternalException)
        {
            DurumYaz("Panoya erişilemedi. Tekrar deneyin.", renk: Color.FromArgb(164, 35, 42));
        }
    }

    private void SayaciGuncelle()
    {
        int bayt = CeviriServisi.MetinBoyutu(kaynakMetin.Text);
        baytSayaci.Text = $"{bayt} / {CeviriServisi.BaytSiniri} bayt";
        baytSayaci.ForeColor = bayt > CeviriServisi.BaytSiniri ? Color.FromArgb(164, 35, 42) : Soluk;
    }

    private void DurumYaz(string metin, Color? renk = null)
    {
        durum.Text = metin;
        durum.ForeColor = renk ?? Soluk;
    }

    private static Label Etiket(string metin) => new()
    {
        Text = metin, AutoSize = true, Margin = new Padding(0, 0, 5, 5)
    };

    private static ComboBox DilKutusu(string ad, string erisilebilirAd)
    {
        var kutu = new ComboBox
        {
            Name = ad,
            AccessibleName = erisilebilirAd,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 12, 14)
        };
        kutu.Items.AddRange(Diller);
        return kutu;
    }

    private static TextBox MetinKutusu(string ad, string erisilebilirAd, bool saltOkunur = false) => new()
    {
        Name = ad,
        AccessibleName = erisilebilirAd,
        Multiline = true,
        ReadOnly = saltOkunur,
        ScrollBars = ScrollBars.Vertical,
        BackColor = Color.White,
        ForeColor = Murekkep,
        Dock = DockStyle.Fill,
        Margin = new Padding(0, 0, 12, 4)
    };

    private sealed record Dil(string Ad, string Kod)
    {
        public override string ToString() => Ad;
    }
}
