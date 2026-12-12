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

public static class KategoriSimge
{
    public static string Al(string? ad)
    {
        var s = (ad ?? "").ToLowerInvariant();
        if (s.Contains("çorba")) return "🍲";
        if (s.Contains("meze")) return "🥙";
        if (s.Contains("salata")) return "🥗";
        if (s.Contains("ana")) return "🍛";
        if (s.Contains("ızgara") || s.Contains("izgara")) return "🥩";
        if (s.Contains("pide")) return "🍕";
        if (s.Contains("tatlı")) return "🍰";
        if (s.Contains("içecek")) return "🥤";
        return "🍽";
    }
}

public static class GorselCiz
{
    // Resmi hedef alanı dolduracak şekilde çizer
    public static void Kapla(Graphics g, Image img, RectangleF hedef)
    {
        var durum = g.Save();
        g.SetClip(hedef, CombineMode.Intersect);
        float oran = Math.Max(hedef.Width / img.Width, hedef.Height / img.Height);
        float w = img.Width * oran, h = img.Height * oran;
        g.DrawImage(img, hedef.X + (hedef.Width - w) / 2, hedef.Y + (hedef.Height - h) / 2, w, h);
        g.Restore(durum);
    }

    // Resim yoksa renkli zemin ve kategori emojisi
    public static void Yer(Graphics g, RectangleF hedef, Color renk, string simge)
    {
        using (var b = new LinearGradientBrush(hedef, Color.FromArgb(80, renk), Color.FromArgb(26, renk), 45f))
            g.FillRectangle(b, hedef);
        using var f = Tema.Yazi("Segoe UI Emoji", Math.Max(14f, hedef.Height * 0.30f));
        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using var br = new SolidBrush(Color.FromArgb(230, renk));
        g.DrawString(simge, f, br, hedef, sf);
    }
}

// Düzenleme panelindeki büyük önizleme
public class GorselOnizleme : Control
{
    private Image? _resim;
    private Color _renk = Tema.Turuncu;
    private string _simge = "🍽";

    public Image? Resim { get => _resim; set { _resim = value; Invalidate(); } }
    public Color Renk { get => _renk; set { _renk = value; Invalidate(); } }
    public string Simge { get => _simge; set { _simge = value; Invalidate(); } }

    public GorselOnizleme()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Color.White);
        Tema.Basla(g, this, out int w, out int h);

        var r = new RectangleF(0, 0, w - 1, h - 1);
        using var yol = Tema.Yuvarlak(r, 14);
        var durum = g.Save();
        g.SetClip(yol, CombineMode.Intersect);
        if (_resim != null) GorselCiz.Kapla(g, _resim, r);
        else
        {
            GorselCiz.Yer(g, r, _renk, _simge);
            using var f = Tema.Yazi("Segoe UI", 9f);
            using var b = new SolidBrush(Tema.Gri);
            using var sf = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString("Görsel eklenmedi", f, b, new RectangleF(0, h - 28, w, 20), sf);
        }
        g.Restore(durum);
        using var p = new Pen(Tema.Cerceve, 1.2f);
        g.DrawPath(p, yol);
    }
}

// Ürün Yönetimi: resimli ürün kartları
public class UrunVitrini : Control
{
    private List<UrunSatiri> _urunler = new();
    private List<KategoriKaydi> _kategoriler = new();
    private int _kategoriId;
    private int _hoverKart = -1;
    private int _hoverChip = -1;
    private float _kaydir;
    private string _arama = "";
    private int _seciliId;
    private const int KartH = 214, ImgH = 124, Bosluk = 14, MinW = 210, ChipH = 34;

    public event Action<int>? UrunSecildi;
    public event Action? YeniIstendi;

    public int SeciliId { get => _seciliId; set { _seciliId = value; Invalidate(); } }
    public string Arama { get => _arama; set { _arama = value ?? ""; _kaydir = 0; Invalidate(); } }

    public UrunVitrini()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    private float K => DeviceDpi / 96f;

    public void Ayarla(List<UrunSatiri> urunler, List<KategoriKaydi> kategoriler)
    {
        _urunler = urunler;
        _kategoriler = kategoriler;
        Invalidate();
    }

    private List<UrunSatiri> Gorunen()
    {
        IEnumerable<UrunSatiri> q = _urunler;
        if (_kategoriId != 0) q = q.Where(u => u.KategoriId == _kategoriId);
        if (_arama.Length > 0) q = q.Where(u => u.Ad.Contains(_arama, StringComparison.CurrentCultureIgnoreCase));
        return q.ToList();
    }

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

    // i = 0 "Yeni ürün" kartı, i >= 1 ürünler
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
        int adet = Gorunen().Count + 1;
        for (int i = 0; i < adet; i++)
            if (Kart(i, w, gridUst).Contains(q)) { kart = i; return; }
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Focus(); }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Bul(e.Location, out int chip, out int kart);
        if (chip != _hoverChip || kart != _hoverKart)
        {
            _hoverChip = chip; _hoverKart = kart;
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
            _kategoriId = Chipler(Width / K, out _)[chip].Id;
            _kaydir = 0;
            Invalidate();
        }
        else if (kart == 0) YeniIstendi?.Invoke();
        else if (kart > 0) UrunSecildi?.Invoke(Gorunen()[kart - 1].Id);
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        float k = K;
        float w = Width / k, h = Height / k;
        Chipler(w, out float chipYuk);
        float gridUst = chipYuk + 16;
        int satir = (int)Math.Ceiling((Gorunen().Count + 1) / (double)Kolon(w));
        float max = Math.Max(0, satir * (KartH + Bosluk) - (h - gridUst));
        _kaydir = Math.Clamp(_kaydir - e.Delta / 120f * 80f, 0, max);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Color.White);
        Tema.Basla(g, this, out int iw, out int ih);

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
                using (var b = new SolidBrush(aktif ? Color.White : Tema.Koyu)) g.DrawString(metin, f, b, r, sf);
            }
        }

        float gridUst = chipYuk + 16;
        var liste = Gorunen();

        using var fKucuk = Tema.Yazi("Segoe UI", 9f);
        using var fAd = Tema.Yazi("Segoe UI Semibold", 11.5f);
        using var fFiyat = Tema.Yazi("Segoe UI", 14f, FontStyle.Bold);
        using var fRozet = Tema.Yazi("Segoe UI Semibold", 8.5f);
        using var koyu = new SolidBrush(Tema.Koyu);
        using var gri = new SolidBrush(Tema.Gri);
        using var adHiza = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        g.SetClip(new RectangleF(0, gridUst - 2, iw, ih - gridUst + 2));
        for (int i = 0; i <= liste.Count; i++)
        {
            var r = Kart(i, iw, gridUst);
            if (r.Bottom < gridUst || r.Top > ih) continue;
            bool hover = i == _hoverKart;

            if (i == 0)
            {
                using var yolY = Tema.Yuvarlak(r, 14);
                using (var b = new SolidBrush(Color.FromArgb(hover ? 30 : 14, Tema.Turuncu))) g.FillPath(b, yolY);
                using (var p = new Pen(Tema.Turuncu, 1.6f) { DashStyle = DashStyle.Dash }) g.DrawPath(p, yolY);
                var daire = new RectangleF(r.X + r.Width / 2 - 24, r.Y + r.Height / 2 - 44, 48, 48);
                using (var b = new SolidBrush(Tema.Turuncu)) g.FillEllipse(b, daire);
                using (var p = new Pen(Color.White, 3f))
                {
                    float cx = daire.X + 24, cy = daire.Y + 24;
                    g.DrawLine(p, cx - 10, cy, cx + 10, cy);
                    g.DrawLine(p, cx, cy - 10, cx, cy + 10);
                }
                using var fy = Tema.Yazi("Segoe UI Semibold", 11.5f);
                using var by = new SolidBrush(Tema.Turuncu);
                using var sfy = new StringFormat { Alignment = StringAlignment.Center };
                g.DrawString("Yeni ürün ekle", fy, by, new RectangleF(r.X, r.Y + r.Height / 2 + 14, r.Width, 24), sfy);
                continue;
            }

            var u = liste[i - 1];
            bool secili = u.Id == _seciliId;
            Color renk = KategoriRenk.Al(u.KategoriId);

            if (hover || secili)
            {
                using var gp = Tema.Yuvarlak(new RectangleF(r.X + 1, r.Y + 4, r.Width, r.Height), 14);
                using var sb = new SolidBrush(Color.FromArgb(secili ? 44 : 26, 80, 45, 10));
                g.FillPath(sb, gp);
            }
            using var yol2 = Tema.Yuvarlak(r, 14);
            using (var b = new SolidBrush(Color.White)) g.FillPath(b, yol2);

            var durum = g.Save();
            g.SetClip(yol2, CombineMode.Intersect);
            var imgRect = new RectangleF(r.X, r.Y, r.Width, ImgH);
            var resim = GorselDeposu.Yukle(u.Gorsel);
            if (resim != null) GorselCiz.Kapla(g, resim, imgRect);
            else GorselCiz.Yer(g, imgRect, renk, KategoriSimge.Al(u.Kategori));
            if (!u.Aktif)
                using (var b = new SolidBrush(Color.FromArgb(150, 255, 255, 255))) g.FillRectangle(b, imgRect);
            g.Restore(durum);

            if (!u.Aktif)
            {
                var rozet = new RectangleF(r.Right - 66, r.Y + 10, 54, 22);
                using var rp = Tema.Yuvarlak(rozet, 11);
                using (var b = new SolidBrush(Color.FromArgb(220, Tema.Gri))) g.FillPath(b, rp);
                using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString("PASİF", fRozet, Brushes.White, rozet, sf);
            }

            using (var p = new Pen(secili ? Tema.Turuncu : Tema.Cerceve, secili ? 2.6f : 1.2f)) g.DrawPath(p, yol2);

            g.DrawString(u.Ad, fAd, koyu, new RectangleF(r.X + 14, r.Y + ImgH + 10, r.Width - 28, 22), adHiza);
            using (var b = new SolidBrush(renk)) g.FillEllipse(b, r.X + 15, r.Y + ImgH + 38, 7, 7);
            g.DrawString(u.Kategori, fKucuk, gri, r.X + 27, r.Y + ImgH + 33);
            using (var b = new SolidBrush(Tema.Turuncu))
                g.DrawString(Bicim.Para(u.Fiyat), fFiyat, b, r.X + 14, r.Bottom - 32);
        }
        g.ResetClip();
    }
}

// Sipariş ekranındaki menü: kategori sekmeleri + resimli ürün kartları
public class MenuKartListesi : Control
{
    private List<KategoriKaydi> _kategoriler = new();
    private List<UrunKarti> _urunler = new();
    private int _kategoriId;
    private int _hoverKart = -1;
    private int _hoverChip = -1;
    private float _kaydir;
    private const int KartH = 166, ImgH = 88, Bosluk = 12, MinW = 186, ChipH = 34;

    public event Action<int>? UrunSecildi;

    public MenuKartListesi()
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
        int adet = Gorunen().Count;
        for (int i = 0; i < adet; i++)
            if (Kart(i, w, gridUst).Contains(q)) { kart = i; return; }
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Focus(); }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Bul(e.Location, out int chip, out int kart);
        if (chip != _hoverChip || kart != _hoverKart)
        {
            _hoverChip = chip; _hoverKart = kart;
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
            _kategoriId = Chipler(Width / K, out _)[chip].Id;
            _kaydir = 0;
            Invalidate();
        }
        else if (kart >= 0) UrunSecildi?.Invoke(Gorunen()[kart].Id);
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
        _kaydir = Math.Clamp(_kaydir - e.Delta / 120f * 80f, 0, max);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Color.White);
        Tema.Basla(g, this, out int iw, out int ih);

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
                using (var b = new SolidBrush(aktif ? Color.White : Tema.Koyu)) g.DrawString(metin, f, b, r, sf);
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

        using var fAd = Tema.Yazi("Segoe UI Semibold", 11f);
        using var fFiyat = Tema.Yazi("Segoe UI", 13f, FontStyle.Bold);
        using var koyu = new SolidBrush(Tema.Koyu);
        using var adHiza = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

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
                using var sb = new SolidBrush(Color.FromArgb(30, 80, 45, 10));
                g.FillPath(sb, gp);
            }
            using var yol = Tema.Yuvarlak(r, 14);
            using (var b = new SolidBrush(Color.White)) g.FillPath(b, yol);

            var durum = g.Save();
            g.SetClip(yol, CombineMode.Intersect);
            var imgRect = new RectangleF(r.X, r.Y, r.Width, ImgH);
            var resim = GorselDeposu.Yukle(u.Gorsel);
            if (resim != null) GorselCiz.Kapla(g, resim, imgRect);
            else GorselCiz.Yer(g, imgRect, renk, KategoriSimge.Al(u.Kategori));
            g.Restore(durum);

            using (var p = new Pen(hover ? Tema.Turuncu : Tema.Cerceve, hover ? 2f : 1.2f)) g.DrawPath(p, yol);

            g.DrawString(u.Ad, fAd, koyu, new RectangleF(r.X + 12, r.Y + ImgH + 8, r.Width - 24, 22), adHiza);
            using (var b = new SolidBrush(Tema.Turuncu))
                g.DrawString(Bicim.Para(u.Fiyat), fFiyat, b, r.X + 12, r.Bottom - 32);

            var plus = new RectangleF(r.Right - 42, r.Bottom - 42, 30, 30);
            using (var b = new SolidBrush(hover ? Color.FromArgb(190, 80, 25) : Tema.Turuncu)) g.FillEllipse(b, plus);
            using (var p = new Pen(Color.White, 2.5f))
            {
                float cx = plus.X + 15, cy = plus.Y + 15;
                g.DrawLine(p, cx - 6, cy, cx + 6, cy);
                g.DrawLine(p, cx, cy - 6, cx, cy + 6);
            }
        }
        g.ResetClip();
    }
}