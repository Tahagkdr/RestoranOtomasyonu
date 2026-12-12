using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using RestoranOtomasyonu.Services;

namespace RestoranOtomasyonu.Forms;

// ---------------------------------------------------------------- ÜRÜN YÖNETİMİ SAYFASI
public class UrunSayfasi : XtraForm
{
    private readonly UrunYonetimServisi _servis = new();
    private readonly SayfaBasligi _ust = new()
    { Dock = DockStyle.Fill, Baslik = "Ürün Yönetimi", Aciklama = "", Margin = Tema.P(0, 0, 0, 16) };
    private readonly UrunVitrini _vitrin = new() { Dock = DockStyle.Fill };
    private readonly KartPanel _detayKart;

    private readonly GorselOnizleme _onizleme = new() { Height = Tema.S(190) };
    private readonly TextEdit _txtAd = new();
    private readonly SpinEdit _spnFiyat = new();
    private readonly LookUpEdit _cmbKategori = new();
    private readonly CheckEdit _chkAktif = new() { Text = "Menüde aktif (satışa açık)" };
    private readonly LabelControl _durum = new() { Text = "" };
    private readonly System.Windows.Forms.Timer _durumZamanlayici = new() { Interval = 3000 };

    private List<UrunSatiri> _urunler = new();
    private List<KategoriKaydi> _kategoriler = new();
    private int _id;
    private string? _gorselAd;
    private string? _kayitliGorsel;
    private string? _yeniKaynak;
    private Image? _gecici;

    public UrunSayfasi()
    {
        Text = "Ürün Yönetimi";

        var kok = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, Padding = Tema.P(24, 20, 24, 20) };
        var ana = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, ColumnCount = 1, RowCount = 2 };
        ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ana.RowStyles.Add(new RowStyle(SizeType.Absolute, Tema.S(112)));
        ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Sol: ürünler
        var solKart = new KartPanel
        { Baslik = "Menü Ürünleri", Dock = DockStyle.Fill, Margin = Tema.P(0, 0, 16, 0), Padding = Tema.P(18, 58, 18, 18) };
        var arac = new Panel { Dock = DockStyle.Top, Height = Tema.S(44), BackColor = Color.White };
        var txtAra = new TextEdit { Dock = DockStyle.Fill };
        txtAra.Properties.NullValuePrompt = "Ürün ara...";
        txtAra.Properties.NullValuePromptShowForEmptyValue = true;
        txtAra.TextChanged += (s, e) => _vitrin.Arama = txtAra.Text;
        var btnToplu = Dugme("Toplu görsel yükle", Tema.Mavi, false);
        btnToplu.Dock = DockStyle.Right;
        btnToplu.Width = Tema.S(180);
        btnToplu.Click += (s, e) => TopluGorsel();
        var bosluk = new Panel { Dock = DockStyle.Right, Width = Tema.S(10), BackColor = Color.White };
        arac.Controls.Add(txtAra);
        arac.Controls.Add(bosluk);
        arac.Controls.Add(btnToplu);
        // Önce Fill, sonra Top
        solKart.Controls.Add(_vitrin);
        solKart.Controls.Add(arac);

        // Sağ: düzenleme
        _detayKart = new KartPanel
        { Baslik = "Yeni Ürün", Dock = DockStyle.Fill, Margin = Tema.P(0, 0, 0, 0), Padding = Tema.P(20, 58, 20, 16) };
        var akis = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.White
        };
        void Ekle(Control c, int ust = 0) { c.Margin = Tema.P(0, ust, 0, 0); akis.Controls.Add(c); }

        Ekle(_onizleme);

        var btnGorsel = Dugme("Görsel Seç", Tema.Turuncu, true);
        var btnKaldir = Dugme("Kaldır", Tema.Gri, false);
        btnGorsel.Dock = DockStyle.Fill; btnGorsel.Margin = Tema.P(0, 0, 6, 0);
        btnKaldir.Dock = DockStyle.Fill; btnKaldir.Margin = Tema.P(6, 0, 0, 0);
        btnGorsel.Click += (s, e) => GorselSec();
        btnKaldir.Click += (s, e) => GorselKaldir();
        var gorselSatir = new TableLayoutPanel { Height = Tema.S(42), ColumnCount = 2, RowCount = 1, BackColor = Color.White };
        gorselSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        gorselSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        gorselSatir.Controls.Add(btnGorsel, 0, 0);
        gorselSatir.Controls.Add(btnKaldir, 1, 0);
        Ekle(gorselSatir, 10);

        Ekle(Etiket("Ürün adı"), 12); Ekle(_txtAd);
        Ekle(Etiket("Fiyat (₺)"), 10); Ekle(_spnFiyat);
        Ekle(Etiket("Kategori"), 10); Ekle(_cmbKategori);
        Ekle(_chkAktif, 12);

        _spnFiyat.Properties.MinValue = 0;
        _spnFiyat.Properties.MaxValue = 100000;
        _spnFiyat.Properties.Increment = 5;
        _spnFiyat.Properties.Mask.EditMask = "n2";
        _spnFiyat.Properties.Mask.UseMaskAsDisplayFormat = true;
        _cmbKategori.Properties.Columns.Add(new LookUpColumnInfo("Ad", "Kategori"));
        _cmbKategori.Properties.DisplayMember = "Ad";
        _cmbKategori.Properties.ValueMember = "Id";
        _cmbKategori.Properties.ShowHeader = false;
        _cmbKategori.Properties.NullText = "Kategori seçin...";
        _cmbKategori.EditValueChanged += (s, e) => OnizlemeRenginiGuncelle();

        var btnKaydet = Dugme("Kaydet", Tema.Yesil, true);
        var btnYeni = Dugme("Yeni", Tema.Mavi, false);
        var btnSil = Dugme("Sil", Tema.Kirmizi, false);
        btnKaydet.Dock = DockStyle.Fill; btnKaydet.Margin = Tema.P(0, 0, 6, 0);
        btnYeni.Dock = DockStyle.Fill; btnYeni.Margin = Tema.P(3, 0, 3, 0);
        btnSil.Dock = DockStyle.Fill; btnSil.Margin = Tema.P(6, 0, 0, 0);
        btnKaydet.Click += (s, e) => Kaydet();
        btnYeni.Click += (s, e) => Yeni();
        btnSil.Click += (s, e) => Sil();
        var dugmeSatir = new TableLayoutPanel { Height = Tema.S(46), ColumnCount = 3, RowCount = 1, BackColor = Color.White };
        dugmeSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
        dugmeSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        dugmeSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        dugmeSatir.Controls.Add(btnKaydet, 0, 0);
        dugmeSatir.Controls.Add(btnYeni, 1, 0);
        dugmeSatir.Controls.Add(btnSil, 2, 0);
        Ekle(dugmeSatir, 18);

        _durum.Appearance.ForeColor = Tema.Yesil;
        _durum.Appearance.Font = new Font("Segoe UI Semibold", 10f);
        _durum.Appearance.Options.UseForeColor = true;
        _durum.Appearance.Options.UseFont = true;
        Ekle(_durum, 10);

        void Genislik()
        {
            int sb = akis.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0;
            foreach (Control c in akis.Controls)
                c.Width = Math.Max(60, akis.ClientSize.Width - c.Margin.Horizontal - sb);
        }
        akis.SizeChanged += (s, e) => Genislik();
        _detayKart.Controls.Add(akis);

        var icerik = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, ColumnCount = 2, RowCount = 1, Margin = Tema.P(0, 0, 0, 0) };
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 66));
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        icerik.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        icerik.Controls.Add(solKart, 0, 0);
        icerik.Controls.Add(_detayKart, 1, 0);

        ana.Controls.Add(_ust, 0, 0);
        ana.Controls.Add(icerik, 0, 1);
        kok.Controls.Add(ana);
        Controls.Add(kok);

        _vitrin.UrunSecildi += Sec;
        _vitrin.YeniIstendi += Yeni;

        _durumZamanlayici.Tick += (s, e) => { _durum.Text = ""; _durumZamanlayici.Stop(); };
        Disposed += (s, e) => { _durumZamanlayici.Dispose(); _gecici?.Dispose(); };

        Load += (s, e) =>
        {
            try
            {
                _kategoriler = _servis.Kategoriler();
                _cmbKategori.Properties.DataSource = _kategoriler;
                Yenile(0);
            }
            catch (Exception ex) { Hata(ex); }
            Yeni();
        };
    }

    private static SimpleButton Dugme(string metin, Color renk, bool dolgu)
    {
        var b = new SimpleButton { Text = metin };
        b.LookAndFeel.UseDefaultLookAndFeel = false;
        b.LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        b.Appearance.BackColor = dolgu ? renk : Color.White;
        b.Appearance.ForeColor = dolgu ? Color.White : renk;
        b.Appearance.BorderColor = renk;
        b.Appearance.Font = new Font("Segoe UI Semibold", 10f);
        b.Appearance.Options.UseBackColor = true;
        b.Appearance.Options.UseForeColor = true;
        b.Appearance.Options.UseBorderColor = true;
        b.Appearance.Options.UseFont = true;
        b.Cursor = Cursors.Hand;
        return b;
    }

    private static LabelControl Etiket(string metin)
    {
        var l = new LabelControl { Text = metin };
        l.Appearance.ForeColor = Tema.Gri;
        l.Appearance.Font = new Font("Segoe UI Semibold", 9.5f);
        l.Appearance.Options.UseForeColor = true;
        l.Appearance.Options.UseFont = true;
        return l;
    }

    private static void Hata(Exception ex)
        => XtraMessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);

    private void Yenile(int seciliId)
    {
        _urunler = _servis.Liste();
        _vitrin.Ayarla(_urunler, _kategoriler);
        _vitrin.SeciliId = seciliId;
        int aktif = _urunler.Count(u => u.Aktif);
        int gorselli = _urunler.Count(u => !string.IsNullOrEmpty(u.Gorsel));
        _ust.Aciklama = $"{_urunler.Count} ürün · {aktif} aktif · {gorselli} tanesinde görsel var. Karta tıklayarak düzenleyin.";
    }

    private void Sec(int id)
    {
        var u = _urunler.FirstOrDefault(x => x.Id == id);
        if (u == null) return;

        _id = u.Id;
        _txtAd.Text = u.Ad;
        _spnFiyat.Value = u.Fiyat;
        _cmbKategori.EditValue = u.KategoriId;
        _chkAktif.Checked = u.Aktif;
        _gorselAd = u.Gorsel;
        _kayitliGorsel = u.Gorsel;
        _yeniKaynak = null;
        _gecici?.Dispose();
        _gecici = null;
        _onizleme.Resim = GorselDeposu.Yukle(u.Gorsel);
        OnizlemeRenginiGuncelle();
        HatalariTemizle();
        _detayKart.Baslik = "Ürünü Düzenle";
        _vitrin.SeciliId = id;
    }

    private void Yeni()
    {
        _id = 0;
        _txtAd.Text = "";
        _spnFiyat.Value = 0;
        _cmbKategori.EditValue = null;
        _chkAktif.Checked = true;
        _gorselAd = null;
        _kayitliGorsel = null;
        _yeniKaynak = null;
        _gecici?.Dispose();
        _gecici = null;
        _onizleme.Resim = null;
        OnizlemeRenginiGuncelle();
        HatalariTemizle();
        _detayKart.Baslik = "Yeni Ürün";
        _vitrin.SeciliId = 0;
        _txtAd.Focus();
    }

    private void OnizlemeRenginiGuncelle()
    {
        if (_cmbKategori.EditValue is int kid)
        {
            var k = _kategoriler.FirstOrDefault(x => x.Id == kid);
            _onizleme.Renk = KategoriRenk.Al(kid);
            _onizleme.Simge = KategoriSimge.Al(k?.Ad);
        }
        else
        {
            _onizleme.Renk = Tema.Turuncu;
            _onizleme.Simge = "🍽";
        }
    }

    private void HatalariTemizle()
    {
        _txtAd.ErrorText = "";
        _spnFiyat.ErrorText = "";
        _cmbKategori.ErrorText = "";
    }

    private bool Dogrula()
    {
        HatalariTemizle();
        bool tamam = true;
        if (string.IsNullOrWhiteSpace(_txtAd.Text)) { _txtAd.ErrorText = "Ürün adı boş olamaz."; tamam = false; }
        if (_spnFiyat.Value <= 0) { _spnFiyat.ErrorText = "Fiyat 0'dan büyük olmalı."; tamam = false; }
        if (_cmbKategori.EditValue is not int) { _cmbKategori.ErrorText = "Kategori seçin."; tamam = false; }
        return tamam;
    }

    private void GorselSec()
    {
        using var dlg = new OpenFileDialog
        {
            Title = "Yemek fotoğrafı seçin",
            Filter = "Resimler|*.jpg;*.jpeg;*.png;*.bmp;*.gif"
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;

        try
        {
            using var fs = File.OpenRead(dlg.FileName);
            using var kaynak = Image.FromStream(fs);
            _gecici?.Dispose();
            _gecici = new Bitmap(kaynak);
            _yeniKaynak = dlg.FileName;
            _onizleme.Resim = _gecici;
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show("Bu dosya resim olarak açılamadı: " + ex.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void GorselKaldir()
    {
        _gorselAd = null;
        _yeniKaynak = null;
        _gecici?.Dispose();
        _gecici = null;
        _onizleme.Resim = null;
    }

    private void Kaydet()
    {
        if (!Dogrula()) return;
        try
        {
            string? gorsel = _gorselAd;
            if (_yeniKaynak != null) gorsel = GorselDeposu.Kaydet(_yeniKaynak);

            int kid = (int)_cmbKategori.EditValue;
            int yeniId = _servis.Kaydet(_id, _txtAd.Text, _spnFiyat.Value, kid, _chkAktif.Checked, gorsel);

            if (_kayitliGorsel != null && _kayitliGorsel != gorsel) GorselDeposu.Sil(_kayitliGorsel);

            Yenile(yeniId);
            Sec(yeniId);
            _durum.Text = "✓ Kaydedildi";
            _durumZamanlayici.Stop();
            _durumZamanlayici.Start();
        }
        catch (Exception ex) { Hata(ex); }
    }

    private void Sil()
    {
        if (_id == 0)
        {
            XtraMessageBox.Show("Silmek için önce listeden bir ürün seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (XtraMessageBox.Show($"'{_txtAd.Text}' silinsin mi?", "Onay",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            bool silindi = _servis.Sil(_id);
            if (silindi) GorselDeposu.Sil(_kayitliGorsel);
            else XtraMessageBox.Show("Bu ürün geçmiş siparişlerde kullanıldığı için silinemedi, menüden kaldırmak için pasife alındı.",
                "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Yenile(0);
            Yeni();
        }
        catch (Exception ex) { Hata(ex); }
    }

    private void TopluGorsel()
    {
        using var dlg = new FolderBrowserDialog
        {
            Description = "Resimlerin olduğu klasörü seçin. Dosya adları yemek adıyla aynı olmalı (örn. Adana Kebap.jpg)."
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        try
        {
            int sayi = _servis.GorselleriEslestir(dlg.SelectedPath);
            Yenile(_id);
            if (_id != 0) Sec(_id);
            XtraMessageBox.Show($"{sayi} ürüne görsel eklendi.", "Bilgi");
        }
        catch (Exception ex) { Hata(ex); }
    }
}