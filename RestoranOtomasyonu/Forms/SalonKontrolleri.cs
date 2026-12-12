using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using RestoranOtomasyonu.Models;
using RestoranOtomasyonu.Services;

namespace RestoranOtomasyonu.Forms;

public static class Bicim
{
    public static readonly CultureInfo Tr = new("tr-TR");
    public static string Para(decimal d) => d == Math.Truncate(d) ? d.ToString("C0", Tr) : d.ToString("C2", Tr);
}

public static class KategoriRenk
{
    private static readonly Color[] Renkler =
    {
        Tema.Turuncu, Tema.Yesil, Tema.Mavi, Color.FromArgb(150, 90, 190), Tema.Sari, Tema.Kirmizi
    };
    public static Color Al(int id) => Renkler[Math.Abs(id) % Renkler.Length];
}

// ---------------------------------------------------------------- MASA KARTLARI
public class MasaKartListesi : Control
{
    private List<MasaKarti> _masalar = new();
    private int _seciliId;
    private int _hover = -1;
    private float _kaydir;
    private const int KartH = 120, Bosluk = 12, MinW = 156;

    public event Action<int>? MasaSecildi;

    public MasaKartListesi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    private float K => DeviceDpi / 96f;

    public void Ayarla(List<MasaKarti> masalar, int seciliId)
    {
        _masalar = masalar;
        _seciliId = seciliId;
        Invalidate();
    }

    private static int Kolon(float w) => Math.Max(1, (int)((w + Bosluk) / (MinW + Bosluk)));

    private RectangleF Kutu(int i, float w)
    {
        int kol = Kolon(w);
        float kw = (w - (kol - 1) * Bosluk) / kol;
        return new RectangleF((i % kol) * (kw + Bosluk), (i / kol) * (KartH + Bosluk) - _kaydir, kw, KartH);
    }

    private int Bul(Point p)
    {
        float k = K;
        var q = new PointF(p.X / k, p.Y / k);
        float w = Width / k;
        for (int i = 0; i < _masalar.Count; i++)
            if (Kutu(i, w).Contains(q)) return i;
        return -1;
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Focus(); }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int yeni = Bul(e.Location);
        if (yeni != _hover)
        {
            _hover = yeni;
            Cursor = yeni >= 0 ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = -1;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        int i = Bul(e.Location);
        if (i >= 0) MasaSecildi?.Invoke(_masalar[i].Id);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        float k = K;
        float w = Width / k, h = Height / k;
        int satir = (int)Math.Ceiling(_masalar.Count / (double)Kolon(w));
        float max = Math.Max(0, satir * (KartH + Bosluk) - h);
        _kaydir = Math.Clamp(_kaydir - e.Delta / 120f * 60f, 0, max);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Color.White);
        Tema.Basla(g, this, out int iw, out int ih);

        using var fAd = Tema.Yazi("Segoe UI Semibold", 15f);
        using var fKucuk = Tema.Yazi("Segoe UI", 9.5f);
        using var fTutar = Tema.Yazi("Segoe UI", 15f, FontStyle.Bold);
        using var fDurum = Tema.Yazi("Segoe UI Semibold", 9f);
        using var koyu = new SolidBrush(Tema.Koyu);
        using var gri = new SolidBrush(Tema.Gri);
        using var sagHiza = new StringFormat { Alignment = StringAlignment.Far };

        for (int i = 0; i < _masalar.Count; i++)
        {
            var m = _masalar[i];
            var r = Kutu(i, iw);
            if (r.Bottom < 0 || r.Top > ih) continue;

            Color renk = m.Durum == MasaDurumu.Dolu ? Tema.Kirmizi
                       : m.Durum == MasaDurumu.Rezerve ? Tema.Sari : Tema.Yesil;
            string durumYazi = m.Durum == MasaDurumu.Dolu ? "Dolu"
                             : m.Durum == MasaDurumu.Rezerve ? "Rezerve" : "Boş";
            bool secili = m.Id == _seciliId;
            bool hover = i == _hover;

            if (secili || hover)
            {
                using var gp = Tema.Yuvarlak(new RectangleF(r.X + 1, r.Y + 4, r.Width, r.Height), 14);
                using var sb = new SolidBrush(Color.FromArgb(secili ? 44 : 24, 80, 45, 10));
                g.FillPath(sb, gp);
            }

            using var yol = Tema.Yuvarlak(r, 14);
            using (var b = new SolidBrush(Color.FromArgb(m.Durum == MasaDurumu.Bos ? 22 : 32, renk)))
                g.FillPath(b, yol);
            using (var p = new Pen(secili ? Tema.Turuncu : Color.FromArgb(120, renk), secili ? 2.5f : 1.2f))
                g.DrawPath(p, yol);

            g.DrawString(m.Ad, fAd, koyu, r.X + 14, r.Y + 12);
            g.DrawString($"{m.Kapasite} kişilik", fKucuk, gri, r.X + 15, r.Y + 40);

            // Durum etiketi
            var olcu = g.MeasureString(durumYazi, fDurum);
            var pill = new RectangleF(r.X + 14, r.Bottom - 36, olcu.Width + 22, 24);
            using (var pp = Tema.Yuvarlak(pill, 12))
            using (var b = new SolidBrush(Color.FromArgb(44, renk)))
                g.FillPath(b, pp);
            using (var b = new SolidBrush(renk))
            {
                g.FillEllipse(b, pill.X + 8, pill.Y + 9, 7, 7);
                g.DrawString(durumYazi, fDurum, b, pill.X + 18, pill.Y + 4);
            }

            if (m.Durum == MasaDurumu.Dolu)
            {
                g.DrawString(Bicim.Para(m.Tutar), fTutar, koyu, new RectangleF(r.X, r.Y + 10, r.Width - 14, 26), sagHiza);
                g.DrawString($"{m.Dakika} dk", fKucuk, gri, new RectangleF(r.X, r.Y + 40, r.Width - 14, 20), sagHiza);
            }
        }
    }
}

// ---------------------------------------------------------------- MENÜ (kategori + ürün kartları)
public class UrunKartListesi : Control
{
    private List<KategoriKaydi> _kategoriler = new();
    private List<UrunKarti> _urunler = new();
    private int _kategoriId;
    private int _hoverKart = -1;
    private int _hoverChip = -1;
    private float _kaydir;
    private const int KartH = 104, Bosluk = 12, MinW = 190, ChipH = 34;

    public event Action<int>? UrunSecildi;

    public UrunKartListesi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    private float K => DeviceDpi / 96f;

    public void Ayarla(List<KategoriKaydi> kategoriler, List<UrunKarti> urunler)
    {
        _kategoriler = kategoriler;
        _urunler = urunler;
        Invalidate();
    }

    private List<UrunKarti> Gorunen()
        => _kategoriId == 0 ? _urunler : _urunler.Where(u => u.KategoriId == _kategoriId).ToList();

    private List<(RectangleF R, int Id, string Metin)> Chipler(float w, out float yukseklik)
    {
        var liste = new List<(RectangleF R, int Id, string Metin)>();
        using var g = CreateGraphics();
        using var f = Tema.Yazi("Segoe UI Semibold", 10f);
        var hepsi = new List<(int Id, string Ad)> { (0, "Tümü") };
        hepsi.AddRange(_kategoriler.Select(k => (k.Id, k.Ad)));

        float x = 0, y = 0;
        foreach (var (id, ad) in hepsi)
        {
            float cw = g.MeasureString(ad, f).Width + 30;
            if (x + cw > w && x > 0) { x = 0; y += ChipH + 8; }
            liste.Add((new RectangleF(x, y, cw, ChipH), id, ad));
            x += cw + 8;
        }
        yukseklik = y + ChipH;
        return liste;
    }

    private static int Kolon(float w) => Math.Max(1, (int)((w + Bosluk) / (MinW + Bosluk)));

    private RectangleF Kart(int i, float w, float gridUst)
    {
        int kol = Kolon(w);
        float kw = (w - (kol - 1) * Bosluk) / kol;
        return new RectangleF((i % kol) * (kw + Bosluk), gridUst + (i / kol) * (KartH + Bosluk) - _kaydir, kw, KartH);
    }

    private void Bul(Point p, out int chip, out int kart)
    {
        chip = -1; kart = -1;
        float k = K;
        var q = new PointF(p.X / k, p.Y / k);
        float w = Width / k;
        var chipler = Chipler(w, out float chipYuk);
        for (int i = 0; i < chipler.Count; i++)
            if (chipler[i].R.Contains(q)) { chip = i; return; }

        float gridUst = chipYuk + 16;
        if (q.Y < gridUst) return;
        var liste = Gorunen();
        for (int i = 0; i < liste.Count; i++)
            if (Kart(i, w, gridUst).Contains(q)) { kart = i; return; }
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Focus(); }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Bul(e.Location, out int chip, out int kart);
        if (chip != _hoverChip || kart != _hoverKart)
        {
            _hoverChip = chip;
            _hoverKart = kart;
            Cursor = (chip >= 0 || kart >= 0) ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverChip = -1; _hoverKart = -1;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        Bul(e.Location, out int chip, out int kart);
        if (chip >= 0)
        {
            float w = Width / K;
            _kategoriId = Chipler(w, out _)[chip].Id;
            _kaydir = 0;
            Invalidate();
        }
        else if (kart >= 0)
        {
            UrunSecildi?.Invoke(Gorunen()[kart].Id);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        float k = K;
        float w = Width / k, h = Height / k;
        Chipler(w, out float chipYuk);
        float gridUst = chipYuk + 16;
        int satir = (int)Math.Ceiling(Gorunen().Count / (double)Kolon(w));
        float max = Math.Max(0, satir * (KartH + Bosluk) - (h - gridUst));
        _kaydir = Math.Clamp(_kaydir - e.Delta / 120f * 70f, 0, max);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Color.White);
        Tema.Basla(g, this, out int iw, out int ih);

        // Kategori sekmeleri
        var chipler = Chipler(iw, out float chipYuk);
        using (var f = Tema.Yazi("Segoe UI Semibold", 10f))
        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            for (int i = 0; i < chipler.Count; i++)
            {
                var (r, id, metin) = chipler[i];
                bool aktif = id == _kategoriId;
                using var yol = Tema.Yuvarlak(r, ChipH / 2f);
                Color dolgu = aktif ? Tema.Turuncu
                            : i == _hoverChip ? Color.FromArgb(236, 228, 218) : Color.FromArgb(246, 242, 237);
                using (var b = new SolidBrush(dolgu)) g.FillPath(b, yol);
                using (var b = new SolidBrush(aktif ? Color.White : Tema.Koyu))
                    g.DrawString(metin, f, b, r, sf);
            }
        }

        float gridUst = chipYuk + 16;
        var liste = Gorunen();

        if (liste.Count == 0)
        {
            using var f0 = Tema.Yazi("Segoe UI", 10.5f);
            using var b0 = new SolidBrush(Tema.Gri);
            g.DrawString("Bu kategoride ürün yok", f0, b0, 2, gridUst + 6);
            return;
        }

        using var fKucuk = Tema.Yazi("Segoe UI", 9f);
        using var fAd = Tema.Yazi("Segoe UI Semibold", 11.5f);
        using var fFiyat = Tema.Yazi("Segoe UI", 13f, FontStyle.Bold);
        using var koyu = new SolidBrush(Tema.Koyu);
        using var gri = new SolidBrush(Tema.Gri);
        using var adHiza = new StringFormat { Trimming = StringTrimming.EllipsisWord };

        g.SetClip(new RectangleF(0, gridUst - 2, iw, ih - gridUst + 2));
        for (int i = 0; i < liste.Count; i++)
        {
            var u = liste[i];
            var r = Kart(i, iw, gridUst);
            if (r.Bottom < gridUst || r.Top > ih) continue;
            bool hover = i == _hoverKart;
            Color renk = KategoriRenk.Al(u.KategoriId);

            if (hover)
            {
                using var gp = Tema.Yuvarlak(new RectangleF(r.X + 1, r.Y + 4, r.Width, r.Height), 14);
                using var sb = new SolidBrush(Color.FromArgb(28, 80, 45, 10));
                g.FillPath(sb, gp);
            }
            using var yol = Tema.Yuvarlak(r, 14);
            using (var b = new SolidBrush(Color.White)) g.FillPath(b, yol);
            using (var p = new Pen(hover ? Tema.Turuncu : Tema.Cerceve, hover ? 2f : 1.2f)) g.DrawPath(p, yol);

            using (var b = new SolidBrush(renk)) g.FillEllipse(b, r.X + 14, r.Y + 14, 8, 8);
            g.DrawString(u.Kategori, fKucuk, gri, r.X + 27, r.Y + 8);
            g.DrawString(u.Ad, fAd, koyu, new RectangleF(r.X + 14, r.Y + 30, r.Width - 28, 40), adHiza);
            using (var b = new SolidBrush(Tema.Turuncu))
                g.DrawString(Bicim.Para(u.Fiyat), fFiyat, b, r.X + 14, r.Bottom - 30);

            var plus = new RectangleF(r.Right - 46, r.Bottom - 44, 32, 32);
            using (var b = new SolidBrush(hover ? Color.FromArgb(190, 80, 25) : Tema.Turuncu)) g.FillEllipse(b, plus);
            using (var p = new Pen(Color.White, 2.5f))
            {
                float cx = plus.X + 16, cy = plus.Y + 16;
                g.DrawLine(p, cx - 7, cy, cx + 7, cy);
                g.DrawLine(p, cx, cy - 7, cx, cy + 7);
            }
        }
        g.ResetClip();
    }
}

// ---------------------------------------------------------------- ADİSYON
public class AdisyonPaneli : Control
{
    private string _baslik = "Masa seçin", _alt = "";
    private bool _masaVar;
    private List<AdisyonSatiri> _satirlar = new();
    private decimal _toplam;
    private float _kaydir;
    private bool _hoverHesap;
    private const int BaslikH = 66, SatirH = 72, AltH = 142;

    public event Action<int>? ArtirIstendi;
    public event Action<int>? AzaltIstendi;
    public event Action<int>? SilIstendi;
    public event Action? HesapIstendi;

    public AdisyonPaneli()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    private float K => DeviceDpi / 96f;

    public void Ayarla(string baslik, string alt, bool masaVar, List<AdisyonSatiri> satirlar, decimal toplam)
    {
        _baslik = baslik; _alt = alt; _masaVar = masaVar; _satirlar = satirlar; _toplam = toplam;
        _kaydir = 0;
        Invalidate();
    }

    private RectangleF Eksi(int i) => new RectangleF(0, BaslikH + i * SatirH - _kaydir + 38, 32, 28);
    private RectangleF Arti(int i) => new RectangleF(70, BaslikH + i * SatirH - _kaydir + 38, 32, 28);
    private RectangleF Cop(int i, float w) => new RectangleF(w - 32, BaslikH + i * SatirH - _kaydir + 38, 32, 28);
    private static RectangleF HesapKutu(float w, float h) => new RectangleF(0, h - 68, w, 54);
    private bool Aktif => _masaVar && _satirlar.Count > 0;

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Focus(); }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        float k = K;
        var q = new PointF(e.X / k, e.Y / k);
        bool yeni = Aktif && HesapKutu(Width / k, Height / k).Contains(q);
        if (yeni != _hoverHesap)
        {
            _hoverHesap = yeni;
            Cursor = yeni ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverHesap = false;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        float k = K;
        var q = new PointF(e.X / k, e.Y / k);
        float w = Width / k, h = Height / k;

        if (Aktif && HesapKutu(w, h).Contains(q)) { HesapIstendi?.Invoke(); return; }
        if (q.Y < BaslikH || q.Y > h - AltH) return;

        for (int i = 0; i < _satirlar.Count; i++)
        {
            int id = _satirlar[i].KalemId;
            if (Eksi(i).Contains(q)) { AzaltIstendi?.Invoke(id); return; }
            if (Arti(i).Contains(q)) { ArtirIstendi?.Invoke(id); return; }
            if (Cop(i, w).Contains(q)) { SilIstendi?.Invoke(id); return; }
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        float h = Height / K;
        float max = Math.Max(0, _satirlar.Count * SatirH - (h - AltH - BaslikH));
        _kaydir = Math.Clamp(_kaydir - e.Delta / 120f * 60f, 0, max);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Color.White);
        Tema.Basla(g, this, out int w, out int h);

        using var fBaslik = Tema.Yazi("Segoe UI Semibold", 17f);
        using var fKucuk = Tema.Yazi("Segoe UI", 9.5f);
        using var fAd = Tema.Yazi("Segoe UI Semibold", 11f);
        using var fTutar = Tema.Yazi("Segoe UI Semibold", 11f);
        using var fBuyuk = Tema.Yazi("Segoe UI", 26f, FontStyle.Bold);
        using var koyu = new SolidBrush(Tema.Koyu);
        using var gri = new SolidBrush(Tema.Gri);
        using var sagHiza = new StringFormat { Alignment = StringAlignment.Far };
        using var ortala = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using var kisalt = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        using var cizgi = new Pen(Color.FromArgb(240, 233, 224));

        g.DrawString(_baslik, fBaslik, koyu, 0, 0);
        g.DrawString(_alt, fKucuk, gri, 1, 30);
        g.DrawLine(cizgi, 0, BaslikH - 8, w, BaslikH - 8);

        // Boş durumlar
        if (!_masaVar || _satirlar.Count == 0)
        {
            using var fEmoji = Tema.Yazi("Segoe UI Emoji", 38f);
            using var fYazi = Tema.Yazi("Segoe UI Semibold", 12f);
            using var soluk = new SolidBrush(Color.FromArgb(205, 195, 185));
            float cy = (BaslikH + h - AltH) / 2f;
            g.DrawString(_masaVar ? "🧾" : "🍽", fEmoji, soluk, new RectangleF(0, cy - 60, w, 60), ortala);
            g.DrawString(_masaVar ? "Adisyon boş" : "Bir masa seçin", fYazi, gri, new RectangleF(0, cy, w, 26), ortala);
            g.DrawString(_masaVar ? "Menüden ürüne tıklayarak ekleyin" : "Soldaki kartlardan birine tıklayın",
                fKucuk, gri, new RectangleF(0, cy + 26, w, 22), ortala);
        }

        // Satırlar
        g.SetClip(new RectangleF(0, BaslikH, w, h - AltH - BaslikH));
        for (int i = 0; i < _satirlar.Count; i++)
        {
            var s = _satirlar[i];
            float y = BaslikH + i * SatirH - _kaydir;
            if (y + SatirH < BaslikH || y > h - AltH) continue;

            g.DrawString(s.Ad, fAd, koyu, new RectangleF(0, y + 2, w - 90, 22), kisalt);
            g.DrawString($"{Bicim.Para(s.BirimFiyat)} × {s.Adet}", fKucuk, gri, 0, y + 21);
            g.DrawString(Bicim.Para(s.Tutar), fTutar, koyu, new RectangleF(0, y + 2, w, 22), sagHiza);

            // − sayı +
            foreach (var (kutu, artiMi) in new[] { (Eksi(i), false), (Arti(i), true) })
            {
                using var yol = Tema.Yuvarlak(kutu, 8);
                using (var b = new SolidBrush(Color.FromArgb(246, 242, 237))) g.FillPath(b, yol);
                using (var p = new Pen(Tema.Cerceve)) g.DrawPath(p, yol);
                using var kalem = new Pen(Tema.Koyu, 2f);
                float cx = kutu.X + 16, cy = kutu.Y + 14;
                g.DrawLine(kalem, cx - 5, cy, cx + 5, cy);
                if (artiMi) g.DrawLine(kalem, cx, cy - 5, cx, cy + 5);
            }
            g.DrawString(s.Adet.ToString(), fAd, koyu, new RectangleF(32, y + 38, 38, 28), ortala);

            // Sil
            var cop = Cop(i, w);
            using (var yol = Tema.Yuvarlak(cop, 8))
            using (var b = new SolidBrush(Color.FromArgb(24, Tema.Kirmizi)))
                g.FillPath(b, yol);
            using (var p = new Pen(Tema.Kirmizi, 2f))
            {
                float cx = cop.X + 16, cy = cop.Y + 14;
                g.DrawLine(p, cx - 5, cy - 5, cx + 5, cy + 5);
                g.DrawLine(p, cx - 5, cy + 5, cx + 5, cy - 5);
            }

            g.DrawLine(cizgi, 0, y + SatirH - 3, w, y + SatirH - 3);
        }
        g.ResetClip();

        // Toplam ve Hesabı Kapat
        g.DrawLine(cizgi, 0, h - AltH, w, h - AltH);
        g.DrawString("Toplam", fKucuk, gri, 0, h - AltH + 24);
        g.DrawString(Bicim.Para(_toplam), fBuyuk, koyu, new RectangleF(0, h - AltH + 8, w, 44), sagHiza);

        var kutuH = HesapKutu(w, h);
        using (var yol = Tema.Yuvarlak(kutuH, 14))
        {
            Color renk = !Aktif ? Color.FromArgb(222, 214, 205)
                       : _hoverHesap ? Color.FromArgb(36, 135, 92) : Tema.Yesil;
            using (var b = new SolidBrush(renk)) g.FillPath(b, yol);
        }
        using (var f = Tema.Yazi("Segoe UI Semibold", 13f))
            g.DrawString("Hesabı Kapat", f, Brushes.White, kutuH, ortala);
    }
}