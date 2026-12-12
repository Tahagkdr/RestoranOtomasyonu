using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using DevExpress.XtraEditors;
using RestoranOtomasyonu.Models;

namespace RestoranOtomasyonu.Forms;

public static class Tema
{
    public static readonly Color Zemin = Color.FromArgb(246, 242, 237);
    public static readonly Color Cerceve = Color.FromArgb(232, 224, 214);
    public static readonly Color Koyu = Color.FromArgb(38, 30, 26);
    public static readonly Color Gri = Color.FromArgb(128, 116, 106);
    public static readonly Color Turuncu = Color.FromArgb(217, 101, 38);
    public static readonly Color Yesil = Color.FromArgb(46, 160, 110);
    public static readonly Color Kirmizi = Color.FromArgb(207, 69, 58);
    public static readonly Color Mavi = Color.FromArgb(70, 120, 200);
    public static readonly Color Sari = Color.FromArgb(226, 168, 43);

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

    public static void KartCiz(Graphics g, int w, int h)
    {
        using (var gp = Yuvarlak(new RectangleF(2, 4, w - 5, h - 6), 14))
        using (var sb = new SolidBrush(Color.FromArgb(16, 80, 45, 10)))
            g.FillPath(sb, gp);
        using var yol = Yuvarlak(new RectangleF(1, 1, w - 4, h - 6), 14);
        using var fb = new SolidBrush(Color.White);
        g.FillPath(fb, yol);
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
}

// Başlıklı, yuvarlak köşeli beyaz kart (içine kontrol konur)
public class KartPanel : Panel
{
    public string Baslik { get; set; } = "";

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
        if (string.IsNullOrEmpty(Baslik)) return;
        using var f = Tema.Yazi("Segoe UI Semibold", 12.5f);
        using var b = new SolidBrush(Tema.Koyu);
        g.DrawString(Baslik, f, b, 20, 16);
        using var aksan = new SolidBrush(Tema.Turuncu);
        g.FillRectangle(aksan, 20, 44, 28, 3);
    }
}

// Üstteki özet kartları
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
        Tema.Basla(g, this, out int w, out int h);
        Tema.KartCiz(g, w, h);

        int d = 54;
        var daire = new Rectangle(22, (h - d) / 2 - 2, d, d);
        using (var b = new SolidBrush(Color.FromArgb(34, _renk)))
            g.FillEllipse(b, daire);
        using (var f = Tema.Yazi("Segoe UI Emoji", 18f))
        using (var b = new SolidBrush(_renk))
        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            g.DrawString(_ikon, f, b, daire, sf);

        using (var f = Tema.Yazi("Segoe UI", 10f))
        using (var b = new SolidBrush(Tema.Gri))
            g.DrawString(_baslik, f, b, 92, 20);
        using (var f = Tema.Yazi("Segoe UI", 24f, FontStyle.Bold))
        using (var b = new SolidBrush(Tema.Koyu))
            g.DrawString(_deger, f, b, 90, 38);
        using (var f = Tema.Yazi("Segoe UI", 9f))
        using (var b = new SolidBrush(_renk))
            g.DrawString(_alt, f, b, 92, h - 38);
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

        using var yol = Tema.Yuvarlak(new RectangleF(0, 0, w - 1, h - 1), 18);
        g.SetClip(yol);
        Tema.Kapla(g, Tema.Resim(_resimAdi), w, h);

        using (var lb = new LinearGradientBrush(new Rectangle(0, 0, w, h),
            Color.FromArgb(225, 28, 18, 12), Color.FromArgb(35, 28, 18, 12), LinearGradientMode.Horizontal))
            g.FillRectangle(lb, 0, 0, w, h);

        using (var f = Tema.Yazi("Segoe UI Semibold", 10.5f))
        using (var b = new SolidBrush(Color.FromArgb(255, 196, 140)))
            g.DrawString("HOŞ GELDİNİZ", f, b, 38, 36);
        using (var f = Tema.Yazi("Segoe UI", 36f, FontStyle.Bold))
            g.DrawString(_baslik, f, Brushes.White, 34, 56);
        using (var f = Tema.Yazi("Segoe UI", 13f))
            g.DrawString(_alt, f, Brushes.WhiteSmoke, 38, h - 56);

        using (var f = Tema.Yazi("Segoe UI Light", 40f))
        using (var sf = new StringFormat { Alignment = StringAlignment.Far })
            g.DrawString(_saat, f, Brushes.White, new RectangleF(w - 330, 30, 300, 70), sf);
        using (var f = Tema.Yazi("Segoe UI", 10.5f))
        using (var b = new SolidBrush(Color.FromArgb(120, 230, 170)))
        using (var sf = new StringFormat { Alignment = StringAlignment.Far })
            g.DrawString("● Servis aktif", f, b, new RectangleF(w - 330, 100, 300, 24), sf);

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

        using var yol = Tema.Yuvarlak(new RectangleF(0, 0, w - 1, h - 1), 16);
        g.SetClip(yol);
        Tema.Kapla(g, Tema.Resim("banner.jpg"), w, h);
        using (var lb = new LinearGradientBrush(new Rectangle(0, 0, w, h),
            Color.FromArgb(230, 28, 18, 12), Color.FromArgb(50, 28, 18, 12), LinearGradientMode.Horizontal))
            g.FillRectangle(lb, 0, 0, w, h);

        using (var f = Tema.Yazi("Segoe UI", 26f, FontStyle.Bold))
            g.DrawString(_baslik, f, Brushes.White, 30, h / 2f - 38);
        using (var f = Tema.Yazi("Segoe UI", 11.5f))
        using (var b = new SolidBrush(Color.FromArgb(230, 220, 208)))
            g.DrawString(_aciklama, f, b, 32, h / 2f + 6);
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
                v.Appearance.EvenRow.BackColor = Color.FromArgb(251, 248, 244);
                v.RowHeight = Tema.S(36);
                v.ColumnPanelRowHeight = Tema.S(40);
                v.Appearance.HeaderPanel.Font = Tema.Yazi("Segoe UI Semibold", 10f);
                v.Appearance.HeaderPanel.ForeColor = Tema.Koyu;
            }
            GridleriDuzenle(c);
        }
    }
}

public class SatirOgesi
{
    public string Sol = "";
    public string Alt = "";
    public string Sag = "";
    public float Oran = -1;
    public Color Renk = Tema.Turuncu;
}

// Sıralı liste (açık adisyonlar, çok satanlar)
public class SatirListesi : Control
{
    private List<SatirOgesi> _ogeler = new();
    public string BosMesaj { get; set; } = "Kayıt yok";

    public SatirListesi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    public void Ayarla(IEnumerable<SatirOgesi> ogeler)
    {
        _ogeler = ogeler.ToList();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Color.White);
        Tema.Basla(g, this, out int w, out int h);

        if (_ogeler.Count == 0)
        {
            using var f0 = Tema.Yazi("Segoe UI", 10.5f);
            using var b0 = new SolidBrush(Tema.Gri);
            g.DrawString(BosMesaj, f0, b0, 2, 8);
            return;
        }

        const int satir = 58;
        using var fKalin = Tema.Yazi("Segoe UI Semibold", 10.5f);
        using var fKucuk = Tema.Yazi("Segoe UI", 9f);
        using var koyu = new SolidBrush(Tema.Koyu);
        using var gri = new SolidBrush(Tema.Gri);
        using var cizgi = new Pen(Color.FromArgb(240, 233, 224));
        using var sagHiza = new StringFormat { Alignment = StringAlignment.Far };
        using var ortala = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        int y = 0;
        for (int i = 0; i < _ogeler.Count && y < h; i++, y += satir)
        {
            var o = _ogeler[i];
            var daire = new Rectangle(0, y + 8, 36, 36);
            using (var b = new SolidBrush(Color.FromArgb(34, o.Renk)))
                g.FillEllipse(b, daire);
            using (var b = new SolidBrush(o.Renk))
                g.DrawString((i + 1).ToString(), fKalin, b, daire, ortala);

            g.DrawString(o.Sol, fKalin, koyu, 48, y + 6);
            g.DrawString(o.Alt, fKucuk, gri, 48, y + 27);
            g.DrawString(o.Sag, fKalin, koyu, new RectangleF(0, y + 6, w - 2, 24), sagHiza);

            if (o.Oran >= 0)
            {
                float bw = w - 50;
                using (var b = new SolidBrush(Color.FromArgb(240, 233, 224)))
                    g.FillRectangle(b, 48, y + 47, bw, 5);
                using (var b = new SolidBrush(o.Renk))
                    g.FillRectangle(b, 48, y + 47, Math.Max(6, bw * o.Oran), 5);
            }

            g.DrawLine(cizgi, 0, y + satir - 1, w, y + satir - 1);
        }
    }
}

// Masaların renkli durum kutucukları
public class MasaDurumPanel : Control
{
    private List<(string Ad, MasaDurumu Durum)> _masalar = new();

    public MasaDurumPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    public void Ayarla(IEnumerable<(string Ad, MasaDurumu Durum)> masalar)
    {
        _masalar = masalar.ToList();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Color.White);
        Tema.Basla(g, this, out int gw, out int gh);
        if (_masalar.Count == 0 || gw < 100) return;

        int kolon = Math.Max(2, (gw + 8) / 108);
        float w = (gw - (kolon - 1) * 8f) / kolon;
        const float h = 54f;

        using var fAd = Tema.Yazi("Segoe UI Semibold", 9.5f);
        using var fDurum = Tema.Yazi("Segoe UI", 8.5f);

        for (int i = 0; i < _masalar.Count; i++)
        {
            var (ad, durum) = _masalar[i];
            float x = (i % kolon) * (w + 8);
            float y = (i / kolon) * (h + 8);
            if (y + h > gh + 4) break;

            Color renk = durum == MasaDurumu.Dolu ? Tema.Kirmizi
                       : durum == MasaDurumu.Rezerve ? Tema.Sari : Tema.Yesil;
            string yazi = durum == MasaDurumu.Dolu ? "Dolu"
                        : durum == MasaDurumu.Rezerve ? "Rezerve" : "Boş";

            using var yol = Tema.Yuvarlak(new RectangleF(x, y, w, h), 10);
            using (var b = new SolidBrush(Color.FromArgb(26, renk))) g.FillPath(b, yol);
            using (var p = new Pen(Color.FromArgb(110, renk))) g.DrawPath(p, yol);
            using (var b = new SolidBrush(renk)) g.FillEllipse(b, x + 10, y + 10, 10, 10);
            using (var b = new SolidBrush(Tema.Koyu)) g.DrawString(ad, fAd, b, x + 25, y + 6);
            using (var b = new SolidBrush(renk)) g.DrawString(yazi, fDurum, b, x + 10, y + 29);
        }
    }
}