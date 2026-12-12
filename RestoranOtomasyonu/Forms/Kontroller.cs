using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;
using DevExpress.XtraEditors;

namespace RestoranOtomasyonu.Forms;

public static class Tema
{
    public static readonly Color Zemin = Color.FromArgb(248, 243, 236);
    public static readonly Color Cerceve = Color.FromArgb(234, 224, 212);
    public static readonly Color Koyu = Color.FromArgb(33, 27, 24);
    public static readonly Color Gri = Color.FromArgb(118, 108, 100);
    public static readonly Color Turuncu = Color.FromArgb(214, 106, 44);
    public static readonly Color Yesil = Color.FromArgb(47, 143, 105);
    public static readonly Color Kirmizi = Color.FromArgb(196, 64, 64);
    public static readonly Color Mavi = Color.FromArgb(62, 108, 176);
    public static readonly Color Sari = Color.FromArgb(219, 162, 48);
    public static readonly Color Mor = Color.FromArgb(112, 84, 140);
    public static readonly Color Pembe = Color.FromArgb(158, 52, 66);
    public static readonly Color Turkuaz = Color.FromArgb(40, 150, 150);

    // Ekran ölçeği (%100 = 1, %150 = 1.5)
    public static float Olcek { get; } = SistemOlcegi();

    private static float SistemOlcegi()
    {
        try
        {
            using var g = Graphics.FromHwnd(IntPtr.Zero);
            return g.DpiX / 96f;
        }
        catch { return 1f; }
    }

    public static int S(int v) => (int)Math.Round(v * Olcek);
    public static Padding P(int l, int t, int r, int b) => new Padding(S(l), S(t), S(r), S(b));

    // Piksel cinsinden yazı tipi (ölçekleme çizim sırasında yapılır)
    public static Font Yazi(string aile, float punto, FontStyle stil = FontStyle.Regular)
        => new Font(aile, punto * 96f / 72f, stil, GraphicsUnit.Pixel);

    public static Color Aydinlat(Color c, float f)
        => Color.FromArgb(c.A, (int)(c.R + (255 - c.R) * f), (int)(c.G + (255 - c.G) * f), (int)(c.B + (255 - c.B) * f));

    public static Color Karart(Color c, float f)
        => Color.FromArgb(c.A, (int)(c.R * (1 - f)), (int)(c.G * (1 - f)), (int)(c.B * (1 - f)));

    // Gradyanın ikinci rengi: uyumlu bir "komşu" renk
    public static Color EsRenk(Color c)
    {
        int k = c.ToArgb();
        if (k == Turuncu.ToArgb()) return Sari;
        if (k == Yesil.ToArgb()) return Turkuaz;
        if (k == Mavi.ToArgb()) return Mor;
        if (k == Sari.ToArgb()) return Turuncu;
        if (k == Kirmizi.ToArgb()) return Pembe;
        if (k == Mor.ToArgb()) return Mavi;
        return Karart(c, 0.35f);
    }

    private static readonly Dictionary<string, Image?> _onbellek = new();

    public static Image? Resim(string ad)
    {
        if (_onbellek.TryGetValue(ad, out var r)) return r;
        Image? sonuc = null;
        try
        {
            var yol = Path.Combine(AppContext.BaseDirectory, "Assets", ad);
            if (File.Exists(yol))
            {
                using var kaynak = Image.FromFile(yol);
                sonuc = new Bitmap(kaynak);
            }
        }
        catch { sonuc = null; }
        _onbellek[ad] = sonuc;
        return sonuc;
    }

    // Çizime başlarken: ekran ölçeğini uygular, bundan sonra 96 dpi'lik "mantıksal" birimlerle çizilir
    public static void Basla(Graphics g, Control c, out int w, out int h)
    {
        float k = c.DeviceDpi / 96f;
        g.ScaleTransform(k, k);
        w = (int)Math.Ceiling(c.Width / k);
        h = (int)Math.Ceiling(c.Height / k);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
    }

    public static GraphicsPath Yuvarlak(RectangleF r, float yaricap)
    {
        var p = new GraphicsPath();
        float d = yaricap * 2;
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    // Beyaz kart: sıcak gölge + üstte renkli şerit
    public static void KartCiz(Graphics g, int w, int h)
    {
        for (int i = 3; i >= 1; i--)
        {
            using var gp = Yuvarlak(new RectangleF(2 - i, 7 - i, w - 5 + 2 * i, h - 6 + 2 * i), 14 + i);
            using var sb = new SolidBrush(Color.FromArgb(7 + (4 - i) * 3, 150, 70, 20));
            g.FillPath(sb, gp);
        }

        using var yol = Yuvarlak(new RectangleF(1, 1, w - 4, h - 6), 14);
        using (var fb = new SolidBrush(Color.White)) g.FillPath(fb, yol);

        var durum = g.Save();
        g.SetClip(yol, CombineMode.Intersect);
        using (var lb = new LinearGradientBrush(new RectangleF(1, 1, w - 4, 5), Turuncu, Pembe, LinearGradientMode.Horizontal))
            g.FillRectangle(lb, 1, 1, w - 4, 5);
        g.Restore(durum);

        using var pen = new Pen(Cerceve);
        g.DrawPath(pen, yol);
    }

    // Fotoğrafı alanı dolduracak şekilde çizer (yoksa turuncu-kahverengi geçiş)
    public static void Kapla(Graphics g, Image? r, int w, int h)
    {
        if (r != null)
        {
            float oran = Math.Max((float)w / r.Width, (float)h / r.Height);
            float iw = r.Width * oran, ih = r.Height * oran;
            g.DrawImage(r, (w - iw) / 2, (h - ih) / 2, iw, ih);
        }
        else
        {
            using var gecis = new LinearGradientBrush(new Rectangle(0, 0, w, h),
                Color.FromArgb(184, 67, 26), Color.FromArgb(35, 28, 24), 0f);
            g.FillRectangle(gecis, 0, 0, w, h);
        }
    }

    // Fotoğrafın üstüne sıcak kaplama: koyu espresso - terracotta - altın, süs daireleri ve alt şerit
    public static void Kaplama(Graphics g, int w, int h, int alfa)
    {
        var alan = new Rectangle(0, 0, w, h);
        using (var lb = new LinearGradientBrush(alan, Color.White, Color.White, LinearGradientMode.Horizontal))
        {
            lb.InterpolationColors = new ColorBlend(3)
            {
                Positions = new[] { 0f, 0.55f, 1f },
                Colors = new[]
                {
                    Color.FromArgb(Math.Min(255, alfa + 30), 52, 22, 24),
                    Color.FromArgb((int)(alfa * 0.72), 168, 72, 36),
                    Color.FromArgb(Math.Max(0, alfa - 190), 214, 150, 52)
                }
            };
            g.FillRectangle(lb, alan);
        }

        using (var b = new SolidBrush(Color.FromArgb(16, 255, 255, 255)))
        {
            g.FillEllipse(b, w - 230, -100, 320, 320);
            g.FillEllipse(b, w - 110, h - 90, 190, 190);
        }

        using (var sb = new LinearGradientBrush(new Rectangle(0, h - 5, w, 5), Sari, Turuncu, LinearGradientMode.Horizontal))
            g.FillRectangle(sb, 0, h - 5, w, 5);
    }
}

// Başlıklı, yuvarlak köşeli beyaz kart (içine kontrol konur)
public class KartPanel : Panel
{
    private string _baslik = "";
    public string Baslik { get => _baslik; set { _baslik = value; Invalidate(); } }

    public KartPanel()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Tema.Zemin;
        Padding = Tema.P(18, 54, 18, 16);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        Tema.Basla(g, this, out int w, out int h);
        Tema.KartCiz(g, w, h);
        if (string.IsNullOrEmpty(_baslik)) return;
        using var f = Tema.Yazi("Segoe UI Semibold", 13f);
        using var b = new SolidBrush(Tema.Koyu);
        g.DrawString(_baslik, f, b, 20, 17);
        using var aksan = new LinearGradientBrush(new RectangleF(20, 45, 36, 4), Tema.Turuncu, Tema.Pembe, LinearGradientMode.Horizontal);
        g.FillRectangle(aksan, 20, 45, 36, 4);
    }
}

// Üstteki özet kartları: tam renkli gradyan kart
public class KpiKarti : Control
{
    private string _baslik = "", _deger = "", _alt = "", _ikon = "";
    private Color _renk = Tema.Turuncu;

    public string Baslik { get => _baslik; set { _baslik = value; Invalidate(); } }
    public string Deger { get => _deger; set { _deger = value; Invalidate(); } }
    public string Alt { get => _alt; set { _alt = value; Invalidate(); } }
    public string Ikon { get => _ikon; set { _ikon = value; Invalidate(); } }
    public Color Renk { get => _renk; set { _renk = value; Invalidate(); } }

    public KpiKarti()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Tema.Zemin;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Tema.Zemin);
        if (Width < 20 || Height < 20) return;
        Tema.Basla(g, this, out int w, out int h);

        var kart = new RectangleF(2, 2, w - 6, h - 12);

        // yumuşak renkli parlama
        for (int i = 3; i >= 1; i--)
        {
            using var gp = Tema.Yuvarlak(new RectangleF(kart.X - i, kart.Y + 6 - i, kart.Width + 2 * i, kart.Height + 2 * i), 18 + i);
            using var sb = new SolidBrush(Color.FromArgb(18 + (3 - i) * 8, _renk));
            g.FillPath(sb, gp);
        }

        using var yol = Tema.Yuvarlak(kart, 18);
        using (var lb = new LinearGradientBrush(kart, Tema.Aydinlat(_renk, 0.08f), Tema.EsRenk(_renk), 35f))
            g.FillPath(lb, yol);

        // süs daireleri
        var durum = g.Save();
        g.SetClip(yol, CombineMode.Intersect);
        using (var b = new SolidBrush(Color.FromArgb(30, 255, 255, 255)))
        {
            g.FillEllipse(b, kart.Right - 90, kart.Y - 40, 140, 140);
            g.FillEllipse(b, kart.Right - 40, kart.Bottom - 50, 90, 90);
        }
        g.Restore(durum);

        int d = 54;
        var daire = new RectangleF(22, kart.Y + (kart.Height - d) / 2, d, d);
        using (var b = new SolidBrush(Color.FromArgb(60, 255, 255, 255)))
            g.FillEllipse(b, daire);
        using (var f = Tema.Yazi("Segoe UI Emoji", 18f))
        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            g.DrawString(_ikon, f, Brushes.White, daire, sf);

        using (var f = Tema.Yazi("Segoe UI Semibold", 10.5f))
        using (var b = new SolidBrush(Color.FromArgb(235, 255, 255, 255)))
            g.DrawString(_baslik, f, b, 92, 18);
        using (var f = Tema.Yazi("Segoe UI", 26f, FontStyle.Bold))
            g.DrawString(_deger, f, Brushes.White, 90, 34);
        using (var f = Tema.Yazi("Segoe UI", 9.5f))
        using (var b = new SolidBrush(Color.FromArgb(225, 255, 255, 255)))
            g.DrawString(_alt, f, b, 92, h - 40);
    }
}

// Fotoğraflı büyük kapak (Genel Bakış)
public class HeroPanel : Control
{
    private string _baslik = "", _alt = "", _saat = "";

    public string Baslik { get => _baslik; set { _baslik = value; Invalidate(); } }
    public string AltBaslik { get => _alt; set { _alt = value; Invalidate(); } }
    public string Saat { get => _saat; set { _saat = value; Invalidate(); } }
    private readonly string _resimAdi;

    public HeroPanel(string resimAdi)
    {
        _resimAdi = resimAdi;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Tema.Zemin);
        if (Width < 10 || Height < 10) return;
        Tema.Basla(g, this, out int w, out int h);

        using var yol = Tema.Yuvarlak(new RectangleF(0, 0, w - 1, h - 1), 20);
        g.SetClip(yol);
        Tema.Kapla(g, Tema.Resim(_resimAdi), w, h);
        Tema.Kaplama(g, w, h, 222);

        // "HOŞ GELDİNİZ" etiketi
        using (var f = Tema.Yazi("Segoe UI Semibold", 10f))
        {
            float tw = g.MeasureString("HOŞ GELDİNİZ", f).Width + 26;
            var rozet = new RectangleF(36, 28, tw, 26);
            using (var ry = Tema.Yuvarlak(rozet, 13))
            using (var rb = new SolidBrush(Color.FromArgb(60, 255, 255, 255)))
                g.FillPath(rb, ry);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("HOŞ GELDİNİZ", f, Brushes.White, rozet, sf);
        }
        using (var f = Tema.Yazi("Segoe UI", 38f, FontStyle.Bold))
            g.DrawString(_baslik, f, Brushes.White, 32, 60);
        using (var f = Tema.Yazi("Segoe UI", 13.5f))
            g.DrawString(_alt, f, Brushes.White, 36, h - 60);

        using (var f = Tema.Yazi("Segoe UI Semibold", 40f))
        using (var sf = new StringFormat { Alignment = StringAlignment.Far })
            g.DrawString(_saat, f, Brushes.White, new RectangleF(w - 336, 26, 300, 70), sf);

        // "Servis aktif" hapı
        var canli = new RectangleF(w - 36 - 140, 104, 140, 26);
        using (var cy = Tema.Yuvarlak(canli, 13))
        using (var cb = new SolidBrush(Color.FromArgb(90, 20, 10, 20)))
            g.FillPath(cb, cy);
        using (var f = Tema.Yazi("Segoe UI Semibold", 10f))
        using (var b = new SolidBrush(Color.FromArgb(130, 255, 190)))
        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            g.DrawString("● Servis aktif", f, b, canli, sf);

        g.ResetClip();
    }
}

// Diğer sayfaların üstündeki fotoğraflı başlık
public class SayfaBasligi : Control
{
    private string _baslik = "", _aciklama = "";
    public string Baslik { get => _baslik; set { _baslik = value; Invalidate(); } }
    public string Aciklama { get => _aciklama; set { _aciklama = value; Invalidate(); } }

    public SayfaBasligi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Tema.Zemin);
        if (Width < 10 || Height < 10) return;
        Tema.Basla(g, this, out int w, out int h);

        using var yol = Tema.Yuvarlak(new RectangleF(0, 0, w - 1, h - 1), 18);
        g.SetClip(yol);
        Tema.Kapla(g, Tema.Resim("banner.jpg"), w, h);
        Tema.Kaplama(g, w, h, 215);

        using (var f = Tema.Yazi("Segoe UI", 28f, FontStyle.Bold))
            g.DrawString(_baslik, f, Brushes.White, 30, h / 2f - 40);
        using (var f = Tema.Yazi("Segoe UI", 12f))
            g.DrawString(_aciklama, f, Brushes.White, 32, h / 2f + 8);
        g.ResetClip();
    }
}

// Mevcut bir sayfayı (ürün, rezervasyon, sipariş) başlık + kart içinde gösterir
public class SayfaKabugu : XtraForm
{
    public SayfaKabugu(string baslik, string aciklama, Form ic)
    {
        Text = baslik;

        var kok = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Zemin, Padding = Tema.P(24, 20, 24, 20) };
        var kart = new KartPanel { Dock = DockStyle.Fill, Padding = Tema.P(12, 12, 12, 12) };
        var bosluk = new Panel { Dock = DockStyle.Top, Height = Tema.S(16), BackColor = Tema.Zemin };
        var ust = new SayfaBasligi { Dock = DockStyle.Top, Height = Tema.S(110), Baslik = baslik, Aciklama = aciklama };

        ic.TopLevel = false;
        ic.FormBorderStyle = FormBorderStyle.None;
        ic.Dock = DockStyle.Fill;
        kart.Controls.Add(ic);

        // Önce Fill, sonra üstteki parçalar (yerleşim sırası)
        kok.Controls.Add(kart);
        kok.Controls.Add(bosluk);
        kok.Controls.Add(ust);
        Controls.Add(kok);

        ic.Show();
        GridleriDuzenle(ic);
    }

    private static void GridleriDuzenle(Control kap)
    {
        foreach (Control c in kap.Controls)
        {
            if (c is DevExpress.XtraGrid.GridControl gc &&
                gc.MainView is DevExpress.XtraGrid.Views.Grid.GridView v)
            {
                v.OptionsView.ShowGroupPanel = false;
                v.OptionsView.EnableAppearanceEvenRow = true;
                v.Appearance.EvenRow.BackColor = Color.FromArgb(253, 247, 240);
                v.RowHeight = Tema.S(36);
                v.ColumnPanelRowHeight = Tema.S(40);
                v.Appearance.HeaderPanel.Font = Tema.Yazi("Segoe UI Semibold", 10f);
                v.Appearance.HeaderPanel.ForeColor = Tema.Koyu;
            }
            GridleriDuzenle(c);
        }
    }
}