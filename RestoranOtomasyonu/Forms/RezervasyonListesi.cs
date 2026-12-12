using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using RestoranOtomasyonu.Services;

namespace RestoranOtomasyonu.Forms;

// Gün gün gruplanmış rezervasyon kartları
public class RezervasyonListesi : Control
{
    private record Satir(RectangleF R, bool Baslik, string Metin, int Adet, RezervasyonKaydi? Rez);

    private static readonly CultureInfo Tr = new("tr-TR");
    private static readonly string[] ModAdlari = { "Yaklaşan", "Bugün", "Geçmiş", "Tümü" };
    private const int KartH = 76, BaslikH = 38, Bosluk = 10, ChipH = 34;

    private List<RezervasyonKaydi> _hepsi = new();
    private int _mod;
    private string _arama = "";
    private int _seciliId;
    private int _hoverSatir = -1;
    private int _hoverChip = -1;
    private float _kaydir;

    public event Action<int>? Secildi;

    public int SeciliId { get => _seciliId; set { _seciliId = value; Invalidate(); } }
    public string Arama { get => _arama; set { _arama = value ?? ""; _kaydir = 0; Invalidate(); } }

    public RezervasyonListesi()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
    }

    private float K => DeviceDpi / 96f;

    public void Ayarla(List<RezervasyonKaydi> liste)
    {
        _hepsi = liste;
        Invalidate();
    }

    private int Say(int mod)
    {
        var bugun = DateTime.Today;
        return mod switch
        {
            0 => _hepsi.Count(r => r.Tarih >= bugun),
            1 => _hepsi.Count(r => r.Tarih.Date == bugun),
            2 => _hepsi.Count(r => r.Tarih < bugun),
            _ => _hepsi.Count
        };
    }

    private string ChipMetni(int i) => $"{ModAdlari[i]}  {Say(i)}";

    private List<RezervasyonKaydi> Filtrele()
    {
        var bugun = DateTime.Today;
        IEnumerable<RezervasyonKaydi> q = _mod switch
        {
            0 => _hepsi.Where(r => r.Tarih >= bugun),
            1 => _hepsi.Where(r => r.Tarih.Date == bugun),
            2 => _hepsi.Where(r => r.Tarih < bugun),
            _ => _hepsi.AsEnumerable()
        };
        if (_arama.Length > 0)
            q = q.Where(r => r.Musteri.Contains(_arama, StringComparison.CurrentCultureIgnoreCase)
                          || r.Telefon.Contains(_arama, StringComparison.CurrentCultureIgnoreCase));
        return _mod == 2 ? q.OrderByDescending(r => r.Tarih).ToList() : q.OrderBy(r => r.Tarih).ToList();
    }

    private static string GunEtiketi(DateTime gun)
    {
        string tarih = gun.ToString("d MMMM dddd", Tr);
        if (gun == DateTime.Today) return "Bugün  ·  " + tarih;
        if (gun == DateTime.Today.AddDays(1)) return "Yarın  ·  " + tarih;
        return tarih;
    }

    private static (Color Renk, string Metin) Durum(RezervasyonKaydi r)
    {
        double dk = (r.Tarih - DateTime.Now).TotalMinutes;
        if (dk < -120) return (Tema.Gri, "Geçti");
        if (dk <= 0) return (Tema.Yesil, "Masada");
        if (dk <= 120) return (Tema.Turuncu, "Yaklaşıyor");
        return (Tema.Mavi, "Bekliyor");
    }

    private List<RectangleF> ChipKutulari()
    {
        var kutular = new List<RectangleF>();
        using var g = CreateGraphics();
        using var f = Tema.Yazi("Segoe UI Semibold", 10f);
        float x = 0;
        for (int i = 0; i < ModAdlari.Length; i++)
        {
            float cw = g.MeasureString(ChipMetni(i), f).Width + 30;
            kutular.Add(new RectangleF(x, 0, cw, ChipH));
            x += cw + 8;
        }
        return kutular;
    }

    // Satırların kaydırma uygulanmamış yerleşimi
    private List<Satir> Duzen(float w, out float toplam)
    {
        var liste = new List<Satir>();
        float y = 0;
        foreach (var grup in Filtrele().GroupBy(r => r.Tarih.Date))
        {
            liste.Add(new Satir(new RectangleF(0, y, w, BaslikH), true, GunEtiketi(grup.Key), grup.Count(), null));
            y += BaslikH;
            foreach (var rez in grup)
            {
                liste.Add(new Satir(new RectangleF(0, y, w, KartH), false, "", 0, rez));
                y += KartH + Bosluk;
            }
            y += 6;
        }
        toplam = y;
        return liste;
    }

    private void Bul(Point p, out int chip, out int satir)
    {
        chip = -1; satir = -1;
        var q = new PointF(p.X / K, p.Y / K);
        var kutular = ChipKutulari();
        for (int i = 0; i < kutular.Count; i++)
            if (kutular[i].Contains(q)) { chip = i; return; }

        float ust = ChipH + 16;
        if (q.Y < ust) return;
        var satirlar = Duzen(Width / K, out _);
        for (int i = 0; i < satirlar.Count; i++)
        {
            if (satirlar[i].Baslik) continue;
            var kutu = satirlar[i].R;
            kutu.Offset(0, ust - _kaydir);
            if (kutu.Contains(q)) { satir = i; return; }
        }
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Focus(); }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Bul(e.Location, out int chip, out int satir);
        if (chip != _hoverChip || satir != _hoverSatir)
        {
            _hoverChip = chip; _hoverSatir = satir;
            Cursor = (chip >= 0 || satir >= 0) ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverChip = -1; _hoverSatir = -1;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        Bul(e.Location, out int chip, out int satir);
        if (chip >= 0)
        {
            _mod = chip;
            _kaydir = 0;
            Invalidate();
        }
        else if (satir >= 0)
        {
            var rez = Duzen(Width / K, out _)[satir].Rez;
            if (rez != null) Secildi?.Invoke(rez.Id);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        float h = Height / K;
        Duzen(Width / K, out float toplam);
        float max = Math.Max(0, toplam - (h - (ChipH + 16)));
        _kaydir = Math.Clamp(_kaydir - e.Delta / 120f * 80f, 0, max);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Color.White);
        Tema.Basla(g, this, out int iw, out int ih);

        // Sekmeler
        var kutular = ChipKutulari();
        using (var fChip = Tema.Yazi("Segoe UI Semibold", 10f))
        using (var sfChip = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
        {
            for (int c = 0; c < kutular.Count; c++)
            {
                bool aktif = c == _mod;
                using var yolChip = Tema.Yuvarlak(kutular[c], ChipH / 2f);
                Color dolgu = aktif ? Tema.Turuncu
                            : c == _hoverChip ? Color.FromArgb(236, 228, 218) : Color.FromArgb(246, 242, 237);
                using (var br = new SolidBrush(dolgu)) g.FillPath(br, yolChip);
                using (var br = new SolidBrush(aktif ? Color.White : Tema.Koyu))
                    g.DrawString(ChipMetni(c), fChip, br, kutular[c], sfChip);
            }
        }

        float ust = ChipH + 16;
        var satirlar = Duzen(iw, out _);
        if (satirlar.Count == 0)
        {
            using var fBos = Tema.Yazi("Segoe UI Semibold", 12f);
            using var fBos2 = Tema.Yazi("Segoe UI", 10f);
            using var bBos = new SolidBrush(Tema.Koyu);
            using var bBos2 = new SolidBrush(Tema.Gri);
            using var sfBos = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString("Bu görünümde rezervasyon yok", fBos, bBos, new RectangleF(0, ust + 60, iw, 26), sfBos);
            g.DrawString("Sağdaki formdan yeni rezervasyon ekleyebilirsiniz.", fBos2, bBos2, new RectangleF(0, ust + 90, iw, 22), sfBos);
            return;
        }

        using var fBaslik = Tema.Yazi("Segoe UI Semibold", 11.5f);
        using var fAd = Tema.Yazi("Segoe UI Semibold", 12f);
        using var fSaat = Tema.Yazi("Segoe UI", 16f, FontStyle.Bold);
        using var fKucuk = Tema.Yazi("Segoe UI", 9.5f);
        using var fRozet = Tema.Yazi("Segoe UI Semibold", 8.5f);
        using var koyu = new SolidBrush(Tema.Koyu);
        using var gri = new SolidBrush(Tema.Gri);
        using var sfSag = new StringFormat { Alignment = StringAlignment.Far };
        using var sfOrta = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        using var adHiza = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };

        g.SetClip(new RectangleF(0, ust - 2, iw, ih - ust + 2));
        for (int i = 0; i < satirlar.Count; i++)
        {
            var s = satirlar[i];
            var r = s.R;
            r.Offset(0, ust - _kaydir);
            if (r.Bottom < ust || r.Top > ih) continue;

            if (s.Baslik)
            {
                g.DrawString(s.Metin, fBaslik, koyu, 2, r.Y + 8);
                g.DrawString(s.Adet + " rezervasyon", fKucuk, gri, new RectangleF(0, r.Y + 11, iw - 4, 20), sfSag);
                using (var cizgi = new Pen(Tema.Cerceve)) g.DrawLine(cizgi, 0, r.Bottom - 3, iw, r.Bottom - 3);
                continue;
            }

            var rez = s.Rez!;
            var (renk, durumMetni) = Durum(rez);
            bool secili = rez.Id == _seciliId;
            bool hover = i == _hoverSatir;

            if (hover || secili)
            {
                using var golgeYol = Tema.Yuvarlak(new RectangleF(r.X + 1, r.Y + 4, r.Width, r.Height), 14);
                using var golge = new SolidBrush(Color.FromArgb(secili ? 40 : 24, 80, 45, 10));
                g.FillPath(golge, golgeYol);
            }
            using var yol = Tema.Yuvarlak(r, 14);
            using (var zemin = new SolidBrush(Color.White)) g.FillPath(zemin, yol);
            using (var kenar = new Pen(secili ? Tema.Turuncu : hover ? Color.FromArgb(230, 190, 160) : Tema.Cerceve, secili ? 2.4f : 1.2f))
                g.DrawPath(kenar, yol);

            // Saat kutusu
            var zb = new RectangleF(r.X + 10, r.Y + 10, 74, r.Height - 20);
            using (var zy = Tema.Yuvarlak(zb, 12))
            using (var zf = new SolidBrush(Color.FromArgb(32, renk)))
                g.FillPath(zf, zy);
            using (var zr = new SolidBrush(renk))
                g.DrawString(rez.Tarih.ToString("HH:mm", Tr), fSaat, zr, zb, sfOrta);

            // Müşteri ve ayrıntılar
            g.DrawString(rez.Musteri, fAd, koyu, new RectangleF(r.X + 96, r.Y + 14, r.Width - 96 - 112, 24), adHiza);
            string alt = $"{rez.KisiSayisi} kişi  ·  {rez.MasaAdi}";
            if (!string.IsNullOrWhiteSpace(rez.Telefon)) alt += "  ·  " + rez.Telefon;
            g.DrawString(alt, fKucuk, gri, new RectangleF(r.X + 96, r.Y + 44, r.Width - 96 - 14, 20), adHiza);

            // Durum etiketi
            var et = new RectangleF(r.Right - 102, r.Y + 14, 90, 22);
            using (var ey = Tema.Yuvarlak(et, 11))
            using (var ef = new SolidBrush(Color.FromArgb(30, renk)))
                g.FillPath(ef, ey);
            using (var er = new SolidBrush(renk))
                g.DrawString(durumMetni, fRozet, er, et, sfOrta);
        }
        g.ResetClip();
    }
}