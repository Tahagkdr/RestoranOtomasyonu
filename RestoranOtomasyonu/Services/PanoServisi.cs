using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using RestoranOtomasyonu.Data;
using RestoranOtomasyonu.Models;

namespace RestoranOtomasyonu.Services;

public record GunCiro(string Gun, decimal Tutar);
public record AcikAdisyonKaydi(string Masa, int Dakika, decimal Tutar);
public record MasaKaydi(string Ad, MasaDurumu Durum);
public record UrunKaydi(string Ad, int Adet, decimal Ciro);

public class PanoVerisi
{
    public decimal BugunCiro { get; set; }
    public int BugunAdisyon { get; set; }
    public int AcikAdisyon { get; set; }
    public int DoluMasa { get; set; }
    public int ToplamMasa { get; set; }
    public int BugunRezervasyon { get; set; }
    public List<GunCiro> SonYediGun { get; set; } = new();
    public List<AcikAdisyonKaydi> Acik { get; set; } = new();
    public List<MasaKaydi> Masalar { get; set; } = new();
    public List<UrunKaydi> CokSatanlar { get; set; } = new();
}

public class PanoServisi
{
    public PanoVerisi Yukle()
    {
        using var db = new AppDbContext();
        var tr = new CultureInfo("tr-TR");
        var bugun = DateTime.Today;
        var yarin = bugun.AddDays(1);
        var baslangic = bugun.AddDays(-6);

        // Toplamlar SQLite'ta sorguda hesaplanamadığı için bellekte hesaplanır
        var kapali = db.Siparisler.AsNoTracking()
            .Include(s => s.Kalemler).ThenInclude(k => k.Urun)
            .Where(s => s.Odendi || s.KapanisZamani != null)
            .ToList()
            .Where(s => (s.KapanisZamani ?? s.AcilisZamani) >= baslangic)
            .ToList();

        var acik = db.Siparisler.AsNoTracking()
            .Include(s => s.Masa).Include(s => s.Kalemler)
            .Where(s => !s.Odendi && s.KapanisZamani == null)
            .ToList();

        var masalar = db.Masalar.AsNoTracking().OrderBy(m => m.Id).ToList();
        var doluIdler = acik.Select(s => s.MasaId).ToHashSet();

        var v = new PanoVerisi();

        var bugunkuler = kapali.Where(s => (s.KapanisZamani ?? s.AcilisZamani).Date == bugun).ToList();
        v.BugunCiro = bugunkuler.Sum(s => s.Toplam);
        v.BugunAdisyon = bugunkuler.Count;
        v.AcikAdisyon = acik.Count;
        v.ToplamMasa = masalar.Count;
        v.BugunRezervasyon = db.Rezervasyonlar.Count(r => r.Tarih >= bugun && r.Tarih < yarin);

        for (int i = 6; i >= 0; i--)
        {
            var gun = bugun.AddDays(-i);
            var tutar = kapali.Where(s => (s.KapanisZamani ?? s.AcilisZamani).Date == gun).Sum(s => s.Toplam);
            v.SonYediGun.Add(new GunCiro(gun.ToString("ddd dd.MM", tr), tutar));
        }

        foreach (var s in acik.OrderBy(s => s.AcilisZamani))
        {
            int dk = (int)Math.Max(0, (DateTime.Now - s.AcilisZamani).TotalMinutes);
            v.Acik.Add(new AcikAdisyonKaydi(s.Masa?.Ad ?? "Masa", dk, s.Toplam));
        }

        foreach (var m in masalar)
        {
            var durum = doluIdler.Contains(m.Id) ? MasaDurumu.Dolu
                      : m.Durum == MasaDurumu.Rezerve ? MasaDurumu.Rezerve
                      : MasaDurumu.Bos;
            v.Masalar.Add(new MasaKaydi(m.Ad, durum));
        }
        v.DoluMasa = v.Masalar.Count(m => m.Durum == MasaDurumu.Dolu);

        v.CokSatanlar = kapali.SelectMany(s => s.Kalemler)
            .GroupBy(k => k.Urun?.Ad ?? "Ürün")
            .Select(g => new UrunKaydi(g.Key, g.Sum(k => k.Adet), g.Sum(k => k.Adet * k.BirimFiyat)))
            .OrderByDescending(u => u.Adet)
            .Take(5)
            .ToList();

        return v;
    }
}