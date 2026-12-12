using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using RestoranOtomasyonu.Services;

namespace RestoranOtomasyonu.Forms;

public class RezervasyonSayfasi : XtraForm
{
    private readonly RezervasyonYonetimServisi _servis = new();
    private readonly SayfaBasligi _ust = new()
    { Dock = DockStyle.Fill, Baslik = "Rezervasyonlar", Aciklama = "", Margin = Tema.P(0, 0, 0, 16) };
    private readonly RezervasyonListesi _liste = new() { Dock = DockStyle.Fill };
    private readonly KartPanel _formKart;

    private readonly TextEdit _txtMusteri = new();
    private readonly TextEdit _txtTelefon = new();
    private readonly DateEdit _dtTarih = new();
    private readonly TimeEdit _tmSaat = new();
    private readonly SpinEdit _spnKisi = new();
    private readonly LookUpEdit _cmbMasa = new();
    private readonly LabelControl _durum = new() { Text = "" };
    private readonly System.Windows.Forms.Timer _zamanlayici = new() { Interval = 3000 };

    private List<RezervasyonKaydi> _kayitlar = new();
    private List<MasaSecenegi> _masalar = new();
    private int _id;

    public RezervasyonSayfasi()
    {
        Text = "Rezervasyonlar";

        var kok = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, Padding = Tema.P(24, 20, 24, 20) };
        var ana = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, ColumnCount = 1, RowCount = 2 };
        ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ana.RowStyles.Add(new RowStyle(SizeType.Absolute, Tema.S(112)));
        ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Sol: liste
        var solKart = new KartPanel
        { Baslik = "Rezervasyon Listesi", Dock = DockStyle.Fill, Margin = Tema.P(0, 0, 16, 0), Padding = Tema.P(18, 58, 18, 18) };
        var arac = new Panel { Dock = DockStyle.Top, Height = Tema.S(44), BackColor = Color.White };
        var txtAra = new TextEdit { Dock = DockStyle.Fill };
        txtAra.Properties.NullValuePrompt = "Müşteri adı ya da telefon ara...";
        txtAra.Properties.NullValuePromptShowForEmptyValue = true;
        txtAra.TextChanged += (s, e) => _liste.Arama = txtAra.Text;
        var btnExcel = Dugme("Excel'e Aktar", Tema.Mavi, false);
        btnExcel.Dock = DockStyle.Right;
        btnExcel.Width = Tema.S(160);
        btnExcel.Click += (s, e) => Aktar();
        var bosluk = new Panel { Dock = DockStyle.Right, Width = Tema.S(10), BackColor = Color.White };
        arac.Controls.Add(txtAra);
        arac.Controls.Add(bosluk);
        arac.Controls.Add(btnExcel);
        // Önce Fill, sonra Top
        solKart.Controls.Add(_liste);
        solKart.Controls.Add(arac);

        // Sağ: form
        _formKart = new KartPanel
        { Baslik = "Yeni Rezervasyon", Dock = DockStyle.Fill, Margin = Tema.P(0, 0, 0, 0), Padding = Tema.P(20, 58, 20, 16) };
        var akis = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.White
        };
        void Ekle(Control c, int ust = 0) { c.Margin = Tema.P(0, ust, 0, 0); akis.Controls.Add(c); }

        Ekle(Etiket("Müşteri adı"));
        Ekle(_txtMusteri);
        Ekle(Etiket("Telefon"), 12);
        Ekle(_txtTelefon);
        Ekle(Ikili(Etiket("Tarih"), Etiket("Saat"), 22, 58), 12);
        Ekle(Ikili(_dtTarih, _tmSaat, 34, 58));
        Ekle(Etiket("Kişi sayısı"), 12);
        Ekle(_spnKisi);
        Ekle(Etiket("Masa"), 12);
        Ekle(_cmbMasa);

        _txtTelefon.Properties.NullValuePrompt = "05xx xxx xx xx";
        _txtTelefon.Properties.NullValuePromptShowForEmptyValue = true;
        _dtTarih.Properties.Mask.EditMask = "dd.MM.yyyy";
        _dtTarih.Properties.Mask.UseMaskAsDisplayFormat = true;
        _tmSaat.Properties.Mask.EditMask = "HH:mm";
        _tmSaat.Properties.Mask.UseMaskAsDisplayFormat = true;
        _spnKisi.Properties.MinValue = 1;
        _spnKisi.Properties.MaxValue = 30;
        _spnKisi.Properties.IsFloatValue = false;
        _spnKisi.Properties.Mask.EditMask = "N0";
        _cmbMasa.Properties.Columns.Add(new LookUpColumnInfo("Gorunen", "Masa"));
        _cmbMasa.Properties.DisplayMember = "Gorunen";
        _cmbMasa.Properties.ValueMember = "Id";
        _cmbMasa.Properties.ShowHeader = false;
        _cmbMasa.Properties.NullText = "Masa seçin...";

        var btnKaydet = Dugme("Kaydet", Tema.Yesil, true);
        var btnYeni = Dugme("Yeni", Tema.Mavi, false);
        var btnSil = Dugme("Sil", Tema.Kirmizi, false);
        btnKaydet.Click += (s, e) => Kaydet();
        btnYeni.Click += (s, e) => Yeni();
        btnSil.Click += (s, e) => Sil();
        var dugmeSatir = new TableLayoutPanel { Height = Tema.S(46), ColumnCount = 3, RowCount = 1, BackColor = Color.White };
        dugmeSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
        dugmeSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        dugmeSatir.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        btnKaydet.Dock = DockStyle.Fill; btnKaydet.Margin = Tema.P(0, 0, 6, 0);
        btnYeni.Dock = DockStyle.Fill; btnYeni.Margin = Tema.P(3, 0, 3, 0);
        btnSil.Dock = DockStyle.Fill; btnSil.Margin = Tema.P(6, 0, 0, 0);
        dugmeSatir.Controls.Add(btnKaydet, 0, 0);
        dugmeSatir.Controls.Add(btnYeni, 1, 0);
        dugmeSatir.Controls.Add(btnSil, 2, 0);
        Ekle(dugmeSatir, 20);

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
        _formKart.Controls.Add(akis);

        var icerik = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, ColumnCount = 2, RowCount = 1, Margin = Tema.P(0, 0, 0, 0) };
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 64));
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 36));
        icerik.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        icerik.Controls.Add(solKart, 0, 0);
        icerik.Controls.Add(_formKart, 1, 0);

        ana.Controls.Add(_ust, 0, 0);
        ana.Controls.Add(icerik, 0, 1);
        kok.Controls.Add(ana);
        Controls.Add(kok);

        _liste.Secildi += Sec;
        _zamanlayici.Tick += (s, e) => { _durum.Text = ""; _zamanlayici.Stop(); };
        Disposed += (s, e) => _zamanlayici.Dispose();

        Load += (s, e) =>
        {
            try
            {
                _servis.OrnekVeriEkle();
                _masalar = _servis.Masalar();
                _cmbMasa.Properties.DataSource = _masalar;
                Yenile(0);
            }
            catch (Exception ex) { Hata(ex); }
            Yeni();
        };
    }

    private static TableLayoutPanel Ikili(Control a, Control b, int yukseklik, float solYuzde)
    {
        var t = new TableLayoutPanel { Height = Tema.S(yukseklik), ColumnCount = 2, RowCount = 1, BackColor = Color.White };
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, solYuzde));
        t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100 - solYuzde));
        a.Dock = DockStyle.Fill; a.Margin = Tema.P(0, 0, 6, 0);
        b.Dock = DockStyle.Fill; b.Margin = Tema.P(6, 0, 0, 0);
        t.Controls.Add(a, 0, 0);
        t.Controls.Add(b, 1, 0);
        return t;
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
        _kayitlar = _servis.Liste();
        _liste.Ayarla(_kayitlar);
        _liste.SeciliId = seciliId;

        var bugun = _kayitlar.Where(r => r.Tarih.Date == DateTime.Today).ToList();
        int yaklasan = _kayitlar.Count(r => r.Tarih >= DateTime.Today);
        _ust.Aciklama = $"Bugün {bugun.Count} rezervasyon ({bugun.Sum(r => r.KisiSayisi)} kişi) · yaklaşan {yaklasan} · toplam {_kayitlar.Count} kayıt. Karta tıklayarak düzenleyin.";
    }

    private void Sec(int id)
    {
        var r = _kayitlar.FirstOrDefault(x => x.Id == id);
        if (r == null) return;

        _id = r.Id;
        _txtMusteri.Text = r.Musteri;
        _txtTelefon.Text = r.Telefon;
        _dtTarih.DateTime = r.Tarih.Date;
        _tmSaat.Time = r.Tarih;
        _spnKisi.Value = r.KisiSayisi;
        _cmbMasa.EditValue = r.MasaId;
        HatalariTemizle();
        _formKart.Baslik = "Rezervasyonu Düzenle";
        _liste.SeciliId = id;
    }

    private void Yeni()
    {
        _id = 0;
        var t = DateTime.Now.AddHours(1);
        var yuvarla = new DateTime(t.Year, t.Month, t.Day, t.Hour, 0, 0);
        _txtMusteri.Text = "";
        _txtTelefon.Text = "";
        _dtTarih.DateTime = yuvarla.Date;
        _tmSaat.Time = yuvarla;
        _spnKisi.Value = 2;
        _cmbMasa.EditValue = null;
        HatalariTemizle();
        _formKart.Baslik = "Yeni Rezervasyon";
        _liste.SeciliId = 0;
        _txtMusteri.Focus();
    }

    private void HatalariTemizle()
    {
        _txtMusteri.ErrorText = "";
        _dtTarih.ErrorText = "";
        _spnKisi.ErrorText = "";
        _cmbMasa.ErrorText = "";
    }

    private bool Dogrula()
    {
        HatalariTemizle();
        bool tamam = true;
        if (string.IsNullOrWhiteSpace(_txtMusteri.Text)) { _txtMusteri.ErrorText = "Müşteri adı boş olamaz."; tamam = false; }
        if (_dtTarih.EditValue == null) { _dtTarih.ErrorText = "Tarih seçin."; tamam = false; }
        if (_spnKisi.Value < 1) { _spnKisi.ErrorText = "Kişi sayısı en az 1 olmalı."; tamam = false; }
        if (_cmbMasa.EditValue is not int) { _cmbMasa.ErrorText = "Masa seçin."; tamam = false; }
        return tamam;
    }

    private void Kaydet()
    {
        if (!Dogrula()) return;
        try
        {
            var tarih = _dtTarih.DateTime.Date + _tmSaat.Time.TimeOfDay;
            int yeniId = _servis.Kaydet(_id, _txtMusteri.Text, _txtTelefon.Text, tarih,
                (int)_spnKisi.Value, (int)_cmbMasa.EditValue);
            Yenile(yeniId);
            Sec(yeniId);
            _durum.Text = "✓ Kaydedildi";
            _zamanlayici.Stop();
            _zamanlayici.Start();
        }
        catch (InvalidOperationException ex)
        {
            XtraMessageBox.Show(ex.Message, "Rezervasyon kaydedilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex) { Hata(ex); }
    }

    private void Sil()
    {
        if (_id == 0)
        {
            XtraMessageBox.Show("Silmek için önce listeden bir rezervasyon seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (XtraMessageBox.Show($"'{_txtMusteri.Text}' rezervasyonu silinsin mi?", "Onay",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            _servis.Sil(_id);
            Yenile(0);
            Yeni();
        }
        catch (Exception ex) { Hata(ex); }
    }

    private void Aktar()
    {
        using var dlg = new SaveFileDialog
        {
            Filter = "Excel ile açılan dosya (CSV)|*.csv",
            FileName = $"rezervasyonlar-{DateTime.Now:yyyyMMdd}.csv"
        };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        try
        {
            _servis.DisaAktar(dlg.FileName, _kayitlar);
            XtraMessageBox.Show("Dışa aktarıldı. Dosyayı Excel ile açabilirsiniz.", "Bilgi");
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show("Dışa aktarılamadı: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}