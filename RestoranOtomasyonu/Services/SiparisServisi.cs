using Microsoft.EntityFrameworkCore;
using RestoranOtomasyonu.Data;
using RestoranOtomasyonu.Models;

namespace RestoranOtomasyonu.Services;

public class KalemSatiri
{
    public string Urun { get; set; } = "";
    public int Adet { get; set; }
    public decimal BirimFiyat { get; set; }
    public decimal Tutar => Adet * BirimFiyat;
}

public class SiparisServisi
{
    public List<Masa> Masalar()
    {
        using var db = new AppDbContext();
        return db.Masalar.AsNoTracking().OrderBy(m => m.Id).ToList();
    }

    public List<Urun> Urunler()
    {
        using var db = new AppDbContext();
        return db.Urunler.AsNoTracking().Where(u => u.Aktif).OrderBy(u => u.Ad).ToList();
    }

    public List<KalemSatiri> Kalemler(int masaId)
    {
        using var db = new AppDbContext();
        var siparis = db.Siparisler.AsNoTracking()
            .Include(s => s.Kalemler).ThenInclude(k => k.Urun)
            .FirstOrDefault(s => s.MasaId == masaId && !s.Odendi);

        if (siparis == null) return new List<KalemSatiri>();

        return siparis.Kalemler.Select(k => new KalemSatiri
        {
            Urun = k.Urun!.Ad,
            Adet = k.Adet,
            BirimFiyat = k.BirimFiyat
        }).ToList();
    }

    public void KalemEkle(int masaId, int urunId, int adet)
    {
        if (adet <= 0) throw new ArgumentException("Adet 0'dan büyük olmalı.");

        using var db = new AppDbContext();
        var urun = db.Urunler.Find(urunId)
            ?? throw new InvalidOperationException("Ürün bulunamadı.");

        var siparis = db.Siparisler.Include(s => s.Kalemler)
            .FirstOrDefault(s => s.MasaId == masaId && !s.Odendi);

        if (siparis == null)
        {
            siparis = new Siparis { MasaId = masaId };
            db.Siparisler.Add(siparis);
        }

        var kalem = siparis.Kalemler.FirstOrDefault(k => k.UrunId == urunId);
        if (kalem != null) kalem.Adet += adet;
        else siparis.Kalemler.Add(new SiparisKalemi { UrunId = urunId, Adet = adet, BirimFiyat = urun.Fiyat });

        db.Masalar.Find(masaId)!.Durum = MasaDurumu.Dolu;
        db.SaveChanges();
    }

    public decimal HesapKapat(int masaId)
    {
        using var db = new AppDbContext();
        var siparis = db.Siparisler.Include(s => s.Kalemler)
            .FirstOrDefault(s => s.MasaId == masaId && !s.Odendi)
            ?? throw new InvalidOperationException("Bu masada açık sipariş yok.");

        siparis.Odendi = true;
        siparis.KapanisZamani = DateTime.Now;
        var toplam = siparis.Toplam;

        db.Masalar.Find(masaId)!.Durum = MasaDurumu.Bos;
        db.SaveChanges();
        return toplam;
    }
}