using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using RestoranOtomasyonu.Models;
using RestoranOtomasyonu.Services;

namespace RestoranOtomasyonu.Forms;

public class SalonForm : XtraForm
{
    private readonly SalonServisi _servis = new();
    private readonly MasaKartListesi _masalar = new() { Dock = DockStyle.Fill };
    private readonly UrunKartListesi _menu = new() { Dock = DockStyle.Fill };
    private readonly AdisyonPaneli _adisyon = new() { Dock = DockStyle.Fill };
    private readonly SayfaBasligi _ust = new()
    { Dock = DockStyle.Fill, Baslik = "Masalar ve Sipariş", Aciklama = "", Margin = Tema.P(0, 0, 0, 16) };
    private int _seciliMasa;

    public SalonForm()
    {
        Text = "Masalar ve Sipariş";

        var kok = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, Padding = Tema.P(24, 20, 24, 20) };

        var ana = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, ColumnCount = 1, RowCount = 2 };
        ana.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ana.RowStyles.Add(new RowStyle(SizeType.Absolute, Tema.S(112)));
        ana.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var masaKart = new KartPanel
        { Baslik = "Masalar", Dock = DockStyle.Fill, Margin = Tema.P(0, 0, 16, 0), Padding = Tema.P(18, 58, 18, 18) };
        masaKart.Controls.Add(_masalar);

        var menuKart = new KartPanel
        { Baslik = "Menü", Dock = DockStyle.Fill, Margin = Tema.P(0, 0, 16, 0), Padding = Tema.P(18, 58, 18, 18) };
        menuKart.Controls.Add(_menu);

        var adisyonKart = new KartPanel
        { Baslik = "", Dock = DockStyle.Fill, Margin = Tema.P(0, 0, 0, 0), Padding = Tema.P(20, 20, 20, 16) };
        adisyonKart.Controls.Add(_adisyon);

        var icerik = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, ColumnCount = 3, RowCount = 1, Margin = Tema.P(0, 0, 0, 0) };
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        icerik.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        icerik.Controls.Add(masaKart, 0, 0);
        icerik.Controls.Add(menuKart, 1, 0);
        icerik.Controls.Add(adisyonKart, 2, 0);

        ana.Controls.Add(_ust, 0, 0);
        ana.Controls.Add(icerik, 0, 1);
        kok.Controls.Add(ana);
        Controls.Add(kok);

        _masalar.MasaSecildi += id => { _seciliMasa = id; Yenile(); };
        _menu.UrunSecildi += UrunEkle;
        _adisyon.ArtirIstendi += id => KalemDegistir(id, 1);
        _adisyon.AzaltIstendi += id => KalemDegistir(id, -1);
        _adisyon.SilIstendi += id => KalemDegistir(id, -9999);
        _adisyon.HesapIstendi += HesapKapat;

        Load += (s, e) =>
        {
            try { _menu.Ayarla(_servis.Kategoriler(), _servis.Urunler()); }
            catch (Exception ex) { Hata(ex); }
            Yenile();
        };

        var zamanlayici = new System.Windows.Forms.Timer { Interval = 30000 };
        zamanlayici.Tick += (s, e) => Yenile();
        zamanlayici.Start();
        Disposed += (s, e) => zamanlayici.Dispose();
    }

    private static void Hata(Exception ex)
        => XtraMessageBox.Show(ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);

    private void Yenile()
    {
        try
        {
            var masalar = _servis.Masalar();
            if (masalar.Count > 0 && masalar.All(x => x.Id != _seciliMasa))
                _seciliMasa = masalar[0].Id;

            _masalar.Ayarla(masalar, _seciliMasa);

            int dolu = masalar.Count(x => x.Durum == MasaDurumu.Dolu);
            _ust.Aciklama = $"{masalar.Count} masadan {dolu} tanesi dolu. Bir masa seçin, menüden ürüne tıklayarak ekleyin.";

            var secili = masalar.FirstOrDefault(x => x.Id == _seciliMasa);
            if (secili == null)
            {
                _adisyon.Ayarla("Masa seçin", "", false, new List<AdisyonSatiri>(), 0);
                return;
            }

            var a = _servis.Adisyon(secili.Id);
            string alt = a.Satirlar.Count == 0
                ? $"{secili.Kapasite} kişilik · boş"
                : $"{a.Dakika} dk · {a.Satirlar.Sum(x => x.Adet)} ürün";
            _adisyon.Ayarla(secili.Ad, alt, true, a.Satirlar, a.Toplam);
        }
        catch (Exception ex) { Hata(ex); }
    }

    private void UrunEkle(int urunId)
    {
        if (_seciliMasa == 0)
        {
            XtraMessageBox.Show("Önce soldan bir masa seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        try
        {
            _servis.UrunEkle(_seciliMasa, urunId, 1);
            Yenile();
        }
        catch (Exception ex) { Hata(ex); }
    }

    private void KalemDegistir(int kalemId, int fark)
    {
        try
        {
            _servis.KalemAdetDegistir(kalemId, fark);
            Yenile();
        }
        catch (Exception ex) { Hata(ex); }
    }

    private void HesapKapat()
    {
        try
        {
            var a = _servis.Adisyon(_seciliMasa);
            if (a.Satirlar.Count == 0) return;

            if (XtraMessageBox.Show($"{Bicim.Para(a.Toplam)} tahsil edilip hesap kapatılsın mı?", "Hesabı Kapat",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            var toplam = _servis.HesapKapat(_seciliMasa);
            XtraMessageBox.Show($"Hesap kapatıldı. Tahsil edilen: {Bicim.Para(toplam)}", "Bilgi");
            Yenile();
        }
        catch (Exception ex) { Hata(ex); }
    }
}