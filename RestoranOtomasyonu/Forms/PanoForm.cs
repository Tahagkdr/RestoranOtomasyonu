using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using RestoranOtomasyonu.Services;

namespace RestoranOtomasyonu.Forms;

public class PanoForm : XtraForm
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private readonly PanoServisi _servis = new();

    private readonly HeroPanel _hero = new("banner.jpg")
    { Baslik = "Lezzet Durağı", Dock = DockStyle.Fill, Margin = Tema.P(0, 0, 0, 16) };

    private readonly KpiKarti _kCiro = new()
    { Baslik = "Bugünkü ciro", Ikon = "💰", Renk = Tema.Turuncu, Dock = DockStyle.Fill, Margin = Tema.P(0, 0, 16, 0) };
    private readonly KpiKarti _kAcik = new()
    { Baslik = "Açık adisyon", Ikon = "🧾", Renk = Tema.Mavi, Dock = DockStyle.Fill, Margin = Tema.P(0, 0, 16, 0) };
    private readonly KpiKarti _kMasa = new()
    { Baslik = "Dolu masa", Ikon = "🍽", Renk = Tema.Kirmizi, Dock = DockStyle.Fill, Margin = Tema.P(0, 0, 16, 0) };
    private readonly KpiKarti _kRez = new()
    { Baslik = "Bugünkü rezervasyon", Ikon = "📅", Renk = Tema.Yesil, Dock = DockStyle.Fill, Margin = Tema.P(0, 0, 0, 0) };

    private readonly DevExpress.XtraCharts.ChartControl _grafik = new() { Dock = DockStyle.Fill };
    private readonly SatirListesi _cokSatan = new() { Dock = DockStyle.Fill, BosMesaj = "Henüz satış yok" };
    private readonly MasaDurumPanel _masaPanel = new() { Dock = DockStyle.Fill };
    private readonly SatirListesi _acikListe = new() { Dock = DockStyle.Fill, BosMesaj = "Açık adisyon yok" };

    public PanoForm()
    {
        Text = "Genel Bakış";

        var kok = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, Padding = Tema.P(24, 20, 24, 20) };

        var ana = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, ColumnCount = 1, RowCount = 3 };
        ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ana.RowStyles.Add(new RowStyle(SizeType.Absolute, Tema.S(220)));
        ana.RowStyles.Add(new RowStyle(SizeType.Absolute, Tema.S(148)));
        ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var kpi = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, ColumnCount = 4, RowCount = 1, Margin = Tema.P(0, 0, 0, 16) };
        for (int i = 0; i < 4; i++) kpi.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        kpi.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        kpi.Controls.Add(_kCiro, 0, 0);
        kpi.Controls.Add(_kAcik, 1, 0);
        kpi.Controls.Add(_kMasa, 2, 0);
        kpi.Controls.Add(_kRez, 3, 0);

        var grafikKart = new KartPanel { Baslik = "Son 7 Gün Ciro", Dock = DockStyle.Fill, Margin = Tema.P(0, 0, 0, 16) };
        grafikKart.Controls.Add(_grafik);
        var satisKart = new KartPanel { Baslik = "Çok Satanlar (son 7 gün)", Dock = DockStyle.Fill, Margin = Tema.P(0, 0, 0, 0) };
        satisKart.Controls.Add(_cokSatan);
        var masaKart = new KartPanel { Baslik = "Masa Durumu", Dock = DockStyle.Fill, Margin = Tema.P(0, 0, 0, 16) };
        masaKart.Controls.Add(_masaPanel);
        var acikKart = new KartPanel { Baslik = "Açık Adisyonlar", Dock = DockStyle.Fill, Margin = Tema.P(0, 0, 0, 0) };
        acikKart.Controls.Add(_acikListe);

        var sol = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, ColumnCount = 1, RowCount = 2, Margin = Tema.P(0, 0, 16, 0) };
        sol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sol.RowStyles.Add(new RowStyle(SizeType.Percent, 58));
        sol.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        sol.Controls.Add(grafikKart, 0, 0);
        sol.Controls.Add(satisKart, 0, 1);

        var sag = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, ColumnCount = 1, RowCount = 2, Margin = Tema.P(0, 0, 0, 0) };
        sag.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sag.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        sag.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        sag.Controls.Add(masaKart, 0, 0);
        sag.Controls.Add(acikKart, 0, 1);

        var icerik = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, ColumnCount = 2, RowCount = 1, Margin = Tema.P(0, 0, 0, 0) };
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        icerik.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        icerik.Controls.Add(sol, 0, 0);
        icerik.Controls.Add(sag, 1, 0);

        ana.Controls.Add(_hero, 0, 0);
        ana.Controls.Add(kpi, 0, 1);
        ana.Controls.Add(icerik, 0, 2);

        kok.Controls.Add(ana);
        Controls.Add(kok);

        Load += (s, e) => Yukle();

        var zamanlayici = new System.Windows.Forms.Timer { Interval = 30000 };
        zamanlayici.Tick += (s, e) => Yukle();
        zamanlayici.Start();
        Disposed += (s, e) => zamanlayici.Dispose();
    }

    private void Yukle()
    {
        try
        {
            var v = _servis.Yukle();

            _hero.Saat = DateTime.Now.ToString("HH:mm");
            _hero.AltBaslik = DateTime.Now.ToString("d MMMM yyyy, dddd", Tr);

            _kCiro.Deger = v.BugunCiro.ToString("C0", Tr);
            _kCiro.Alt = v.BugunAdisyon == 0 ? "Henüz kapanan hesap yok" : $"{v.BugunAdisyon} hesap kapandı";
            _kAcik.Deger = v.AcikAdisyon.ToString();
            _kAcik.Alt = "şu an serviste";
            _kMasa.Deger = $"{v.DoluMasa} / {v.ToplamMasa}";
            int doluluk = v.ToplamMasa == 0 ? 0 : v.DoluMasa * 100 / v.ToplamMasa;
            _kMasa.Alt = $"%{doluluk} doluluk";
            _kRez.Deger = v.BugunRezervasyon.ToString();
            _kRez.Alt = "bugün için";

            GrafigiCiz(v.SonYediGun);

            _masaPanel.Ayarla(v.Masalar.Select(m => (m.Ad, m.Durum)));

            _acikListe.Ayarla(v.Acik.Select(a => new SatirOgesi
            {
                Sol = a.Masa,
                Alt = $"{a.Dakika} dk önce açıldı",
                Sag = a.Tutar.ToString("C2", Tr),
                Renk = Tema.Mavi
            }));

            int enCok = v.CokSatanlar.Count == 0 ? 1 : v.CokSatanlar.Max(u => u.Adet);
            _cokSatan.Ayarla(v.CokSatanlar.Select(u => new SatirOgesi
            {
                Sol = u.Ad,
                Alt = $"{u.Adet} adet",
                Sag = u.Ciro.ToString("C0", Tr),
                Oran = (float)u.Adet / enCok,
                Renk = Tema.Turuncu
            }));
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show("Genel bakış yüklenemedi: " + ex.Message, "Hata",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void GrafigiCiz(List<GunCiro> veri)
    {
        _grafik.Series.Clear();
        _grafik.Titles.Clear();

        var seri = new DevExpress.XtraCharts.Series("Ciro", DevExpress.XtraCharts.ViewType.Bar);
        seri.ArgumentScaleType = DevExpress.XtraCharts.ScaleType.Qualitative;
        foreach (var g in veri)
            seri.Points.Add(new DevExpress.XtraCharts.SeriesPoint(g.Gun, (double)g.Tutar));
        _grafik.Series.Add(seri);

        seri.View.Color = Tema.Turuncu;
        _grafik.Legend.Visibility = DevExpress.Utils.DefaultBoolean.False;
        _grafik.BorderOptions.Visibility = DevExpress.Utils.DefaultBoolean.False;
        _grafik.BackColor = Color.White;

        if (_grafik.Diagram is DevExpress.XtraCharts.XYDiagram d)
            d.AxisY.GridLines.Color = Color.FromArgb(238, 231, 222);
    }
}