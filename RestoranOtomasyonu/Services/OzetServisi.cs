using System.Globalization;
using Microsoft.EntityFrameworkCore;
using RestoranOtomasyonu.Data;
using RestoranOtomasyonu.Models;

namespace RestoranOtomasyonu.Services;

public class GunlukCiro
{
    public string Gun { get; set; } = "";
    public decimal Tutar { get; set; }
}

public class AcikAdisyonSatiri
{
    public string Masa { get; set; } = "";
    public string Sure { get; set; } = "";
    public decimal Tutar { get; set; }
}

public class OzetKartlari
{
    public decimal BugunCiro { get; set; }
    public int AcikAdisyon { get; set; }
    public int DoluMasa { get; set; }
    public int ToplamMasa { get; set; }
    public int BugunRezervasyon { get; set; }
}

public class OzetServisi
{
    private static readonly CultureInfo Tr = new("tr-TR");

    private static List<Siparis> KapananSiparisler(AppDbContext db, DateTime baslangic)
        => db.Siparisler.AsNoTracking().Include(s => s.Kalemler)
            .Where(s => s.Odendi && s.KapanisZamani != null && s.KapanisZamani >= baslangic)
            .ToList();

    public OzetKartlari Kartlar()
    {
        using var db = new AppDbContext();
        var bugun = DateTime.Today;

        var kapanan = KapananSiparisler(db, bugun);

        return new OzetKartlari
        {
            BugunCiro = kapanan.Sum(s => s.Toplam),
            AcikAdisyon = db.Siparisler.Count(s => !s.Odendi),
            DoluMasa = db.Masalar.Count(m => m.Durum == MasaDurumu.Dolu),
            ToplamMasa = db.Masalar.Count(),
            BugunRezervasyon = db.Rezervasyonlar.Count(r => r.Tarih >= bugun && r.Tarih < bugun.AddDays(1))
        };
    }

    public List<GunlukCiro> SonYediGun()
    {
        using var db = new AppDbContext();
        var baslangic = DateTime.Today.AddDays(-6);
        var kapanan = KapananSiparisler(db, baslangic);

        return Enumerable.Range(0, 7).Select(i =>
        {
            var gun = baslangic.AddDays(i);
            return new GunlukCiro
            {
                Gun = gun.ToString("ddd dd.MM", Tr),
                Tutar = kapanan.Where(s => s.KapanisZamani!.Value.Date == gun).Sum(s => s.Toplam)
            };
        }).ToList();
    }

    public List<AcikAdisyonSatiri> AcikAdisyonlar()
    {
        using var db = new AppDbContext();
        var acik = db.Siparisler.AsNoTracking()
            .Include(s => s.Masa).Include(s => s.Kalemler)
            .Where(s => !s.Odendi).ToList();

        return acik.Select(s => new AcikAdisyonSatiri
        {
            Masa = s.Masa!.Ad,
            Sure = $"{(int)(DateTime.Now - s.AcilisZamani).TotalMinutes} dk",
            Tutar = s.Toplam
        }).ToList();
    }
}