using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DevExpress.XtraEditors;

namespace RestoranOtomasyonu.Forms;

public record MenuOgesi(string Anahtar, string Ikon, string Metin);

// Soldaki koyu, kendi çizdiğimiz menü
public class YanMenu : Control
{
    private readonly List<MenuOgesi> _ogeler = new();
    private int _hover = -1;
    private const int Ust = 150;
    private const int Satir = 50;

    public string Secili { get; private set; } = "";
    public event Action<string>? Secildi;

    private float K => DeviceDpi / 96f;
    private int MantikGenislik => (int)(Width / K);

    public YanMenu()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.FromArgb(32, 25, 21);
    }

    public void Ekle(string anahtar, string ikon, string metin)
    {
        _ogeler.Add(new MenuOgesi(anahtar, ikon, metin));
        Invalidate();
    }

    public void SecimYap(string anahtar)
    {
        Secili = anahtar;
        Invalidate();
    }

    private Rectangle Kutu(int i) => new Rectangle(14, Ust + i * (Satir + 4), MantikGenislik - 28, Satir);

    private int Bul(Point p)
    {
        var q = new Point((int)(p.X / K), (int)(p.Y / K));
        for (int i = 0; i < _ogeler.Count; i++)
            if (Kutu(i).Contains(q)) return i;
        return -1;
    }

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
        if (i < 0) return;
        Secili = _ogeler[i].Anahtar;
        Invalidate();
        Secildi?.Invoke(Secili);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        Tema.Basla(g, this, out int w, out int h);

        // Logo ve restoran adı
        var logo = new Rectangle(22, 30, 48, 48);
        using (var b = new SolidBrush(Tema.Turuncu)) g.FillEllipse(b, logo);
        using (var f = Tema.Yazi("Segoe UI Emoji", 18f))
        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            g.DrawString("🍽", f, Brushes.White, logo, sf);
        using (var f = Tema.Yazi("Segoe UI Semibold", 14f))
            g.DrawString("Lezzet Durağı", f, Brushes.White, 80, 30);
        using (var f = Tema.Yazi("Segoe UI", 8.5f))
        using (var b = new SolidBrush(Color.FromArgb(170, 155, 140)))
            g.DrawString("Restoran Otomasyonu", f, b, 82, 55);

        using (var p = new Pen(Color.FromArgb(28, 255, 255, 255)))
            g.DrawLine(p, 22, 100, w - 22, 100);

        using (var f = Tema.Yazi("Segoe UI Semibold", 8.5f))
        using (var b = new SolidBrush(Color.FromArgb(150, 135, 120)))
            g.DrawString("MENÜ", f, b, 24, 118);

        // Menü öğeleri
        using var fNormal = Tema.Yazi("Segoe UI", 11f);
        using var fSecili = Tema.Yazi("Segoe UI Semibold", 11f);
        using var fIkon = Tema.Yazi("Segoe UI Emoji", 14f);
        for (int i = 0; i < _ogeler.Count; i++)
        {
            var o = _ogeler[i];
            var k = Kutu(i);
            bool secili = o.Anahtar == Secili;

            using (var yol = Tema.Yuvarlak(k, 12))
            {
                if (secili)
                    using (var b = new SolidBrush(Color.FromArgb(48, Tema.Turuncu))) g.FillPath(b, yol);
                else if (i == _hover)
                    using (var b = new SolidBrush(Color.FromArgb(18, 255, 255, 255))) g.FillPath(b, yol);
            }

            if (secili)
                using (var yol = Tema.Yuvarlak(new RectangleF(k.X, k.Y + 12, 4, k.Height - 24), 2))
                using (var b = new SolidBrush(Tema.Turuncu))
                    g.FillPath(b, yol);

            Color yazi = secili ? Color.White : Color.FromArgb(206, 193, 181);
            using (var b = new SolidBrush(secili ? Color.FromArgb(255, 150, 90) : Color.FromArgb(190, 175, 160)))
                g.DrawString(o.Ikon, fIkon, b, k.X + 16, k.Y + 11);
            using (var b = new SolidBrush(yazi))
                g.DrawString(o.Metin, secili ? fSecili : fNormal, b, k.X + 54, k.Y + 14);
        }

        // Alttaki kullanıcı kartı
        var kart = new RectangleF(14, h - 88, w - 28, 66);
        using (var yol = Tema.Yuvarlak(kart, 14))
        using (var b = new SolidBrush(Color.FromArgb(22, 255, 255, 255)))
            g.FillPath(b, yol);
        var avatar = new Rectangle(28, h - 74, 38, 38);
        using (var b = new SolidBrush(Color.FromArgb(90, 120, 200)))
            g.FillEllipse(b, avatar);
        using (var f = Tema.Yazi("Segoe UI Semibold", 12f))
        using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            g.DrawString("Y", f, Brushes.White, avatar, sf);
        using (var f = Tema.Yazi("Segoe UI Semibold", 10.5f))
            g.DrawString("Yönetici", f, Brushes.White, 76, h - 74);
        using (var f = Tema.Yazi("Segoe UI", 8.5f))
        using (var b = new SolidBrush(Color.FromArgb(110, 215, 160)))
            g.DrawString("● Çevrimiçi", f, b, 77, h - 52);
    }
}

public class MainForm : XtraForm
{
    private readonly YanMenu _menu = new() { Dock = DockStyle.Left, Width = Tema.S(260) };
    private readonly Panel _icerik = new() { Dock = DockStyle.Fill, BackColor = Tema.Zemin };
    private Form? _aktif;

    public MainForm()
    {
        Text = "Lezzet Durağı – Restoran Otomasyonu";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(Tema.S(1280), Tema.S(800));

        _menu.Ekle("ozet", "📊", "Genel Bakış");
        _menu.Ekle("siparis", "🍽", "Masalar ve Sipariş");
        _menu.Ekle("urun", "📋", "Ürün Yönetimi");
        _menu.Ekle("rezervasyon", "📅", "Rezervasyonlar");
        _menu.Secildi += Git;

        // Önce Fill, sonra Left eklenmeli (yerleşim sırası)
        Controls.Add(_icerik);
        Controls.Add(_menu);

        Load += (s, e) =>
        {
            _menu.SecimYap("ozet");
            Ac(() => new PanoForm());
        };

        // Pencere tam açıldıktan sonra büyüt (ekran dışına taşmayı önler)
        Shown += (s, e) => WindowState = FormWindowState.Maximized;
    }

    private void Git(string anahtar)
    {
        switch (anahtar)
        {
            case "ozet":
                Ac(() => new PanoForm());
                break;
            case "siparis":
                Ac(() => new SalonForm());
                break;
            case "urun":
                Ac(() => new SayfaKabugu("Ürün Yönetimi", "Menüdeki ürünleri ekleyin, düzenleyin ve fiyatlarını güncelleyin.", new UrunForm()));
                break;
            case "rezervasyon":
                Ac(() => new SayfaKabugu("Rezervasyonlar", "Gelen rezervasyonları takip edin, masa atayın.", new RezervasyonForm()));
                break;
        }
    }

    // Seçilen sayfayı sağ taraftaki alana yerleştirir
    private void Ac(Func<Form> olustur)
    {
        if (_aktif != null)
        {
            _aktif.Close();
            _aktif.Dispose();
        }

        var f = olustur();
        f.TopLevel = false;
        f.FormBorderStyle = FormBorderStyle.None;
        f.Dock = DockStyle.Fill;
        _icerik.Controls.Add(f);
        f.Show();
        _aktif = f;
    }
}