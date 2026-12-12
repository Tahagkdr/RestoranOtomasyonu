using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using RestoranOtomasyonu.Models;

namespace RestoranOtomasyonu.Forms;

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
        using var cizgi = new Pen(Color.FromArgb(244, 234, 222));
        using var sagHiza = new StringFormat { Alignment = StringAlignment.Far };
        using var ortala = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };

        int y = 0;
        for (int i = 0; i < _ogeler.Count && y < h; i++, y += satir)
        {
            var o = _ogeler[i];
            var daire = new Rectangle(0, y + 8, 36, 36);
            using (var lb = new LinearGradientBrush(daire, o.Renk, Tema.EsRenk(o.Renk), 45f))
                g.FillEllipse(lb, daire);
            g.DrawString((i + 1).ToString(), fKalin, Brushes.White, daire, ortala);

            g.DrawString(o.Sol, fKalin, koyu, 48, y + 6);
            g.DrawString(o.Alt, fKucuk, gri, 48, y + 27);
            g.DrawString(o.Sag, fKalin, koyu, new RectangleF(0, y + 6, w - 2, 24), sagHiza);

            if (o.Oran >= 0)
            {
                float bw = w - 50;
                float dolu = Math.Max(8, bw * o.Oran);
                using (var b = new SolidBrush(Color.FromArgb(244, 234, 222)))
                    g.FillRectangle(b, 48, y + 47, bw, 6);
                using (var lb = new LinearGradientBrush(new RectangleF(48, y + 47, dolu, 6), o.Renk, Tema.EsRenk(o.Renk), LinearGradientMode.Horizontal))
                    g.FillRectangle(lb, 48, y + 47, dolu, 6);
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

            var kutu = new RectangleF(x, y, w, h);
            using var yol = Tema.Yuvarlak(kutu, 12);
            using (var lb = new LinearGradientBrush(kutu, Tema.Aydinlat(renk, 0.05f), Tema.Karart(renk, 0.2f), 60f))
                g.FillPath(lb, yol);
            using (var b = new SolidBrush(Color.FromArgb(90, 255, 255, 255)))
                g.FillEllipse(b, x + 10, y + 11, 10, 10);
            g.DrawString(ad, fAd, Brushes.White, x + 25, y + 6);
            g.DrawString(yazi, fDurum, Brushes.White, x + 10, y + 29);
        }
    }
}