using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using RestoranOtomasyonu.Data;
using RestoranOtomasyonu.Models;

namespace RestoranOtomasyonu.Services;

public record MasaKarti(int Id, string Ad, int Kapasite, MasaDurumu Durum, decimal Tutar, int Dakika);
public record KategoriKaydi(int Id, string Ad);
public record UrunKarti(int Id, string Ad, decimal Fiyat, int KategoriId, string Kategori, string? Gorsel);
public record AdisyonSatiri(int KalemId, string Ad, int Adet, decimal BirimFiyat)
{
    public decimal Tutar => Adet * BirimFiyat;
}
public record AdisyonBilgisi(List<AdisyonSatiri> Satirlar, decimal Toplam, int Dakika);

public class SalonServisi
{
    public List<MasaKarti> Masalar()
    {
        using var db = new AppDbContext();
        var masalar = db.Masalar.AsNoTracking().OrderBy(m => m.Id).ToList();
        var acik = db.Siparisler.AsNoTracking().Include(s => s.Kalemler)
            .Where(s => !s.Odendi && s.KapanisZamani == null).ToList();

        var sonuc = new List<MasaKarti>();
        foreach (var m in masalar)
        {
            var s = acik.FirstOrDefault(x => x.MasaId == m.Id);
            if (s != null)
            {
                int dk = (int)Math.Max(0, (DateTime.Now - s.AcilisZamani).TotalMinutes);
                sonuc.Add(new MasaKarti(m.Id, m.Ad, m.Kapasite, MasaDurumu.Dolu, s.Toplam, dk));
            }
            else
            {
                var durum = m.Durum == MasaDurumu.Rezerve ? MasaDurumu.Rezerve : MasaDurumu.Bos;
                sonuc.Add(new MasaKarti(m.Id, m.Ad, m.Kapasite, durum, 0, 0));
            }
        }
        return sonuc;
    }

    public List<KategoriKaydi> Kategoriler()
    {
        using var db = new AppDbContext();
        var tr = StringComparer.Create(new CultureInfo("tr-TR"), true);
        return db.Kategoriler.AsNoTracking().ToList()
            .OrderBy(k => k.Ad, tr)
            .Select(k => new KategoriKaydi(k.Id, k.Ad))
            .ToList();
    }

    public List<UrunKarti> Urunler()
    {
        using var db = new AppDbContext();
        var tr = StringComparer.Create(new CultureInfo("tr-TR"), true);
        return db.Urunler.AsNoTracking().Include(u => u.Kategori).Where(u => u.Aktif).ToList()
            .OrderBy(u => u.Ad, tr)
            .Select(u => new UrunKarti(u.Id, u.Ad, u.Fiyat, u.KategoriId, u.Kategori?.Ad ?? "", u.GorselAdi))
            .ToList();
    }

    public AdisyonBilgisi Adisyon(int masaId)
    {
        using var db = new AppDbContext();
        var s = db.Siparisler.AsNoTracking()
            .Include(x => x.Kalemler).ThenInclude(k => k.Urun)
            .FirstOrDefault(x => x.MasaId == masaId && !x.Odendi && x.KapanisZamani == null);

        if (s == null) return new AdisyonBilgisi(new List<AdisyonSatiri>(), 0, 0);

        var satirlar = s.Kalemler.OrderBy(k => k.Id)
            .Select(k => new AdisyonSatiri(k.Id, k.Urun?.Ad ?? "Ürün", k.Adet, k.BirimFiyat))
            .ToList();
        int dk = (int)Math.Max(0, (DateTime.Now - s.AcilisZamani).TotalMinutes);
        return new AdisyonBilgisi(satirlar, s.Toplam, dk);
    }

    public void UrunEkle(int masaId, int urunId, int adet)
    {
        if (adet <= 0) return;
        using var db = new AppDbContext();

        var urun = db.Urunler.Find(urunId) ?? throw new InvalidOperationException("Ürün bulunamadı.");
        var masa = db.Masalar.Find(masaId) ?? throw new InvalidOperationException("Masa bulunamadı.");

        var sip = db.Siparisler.Include(s => s.Kalemler)
            .FirstOrDefault(s => s.MasaId == masaId && !s.Odendi && s.KapanisZamani == null);
        if (sip == null)
        {
            sip = new Siparis { MasaId = masaId, AcilisZamani = DateTime.Now };
            db.Siparisler.Add(sip);
        }

        var kalem = sip.Kalemler.FirstOrDefault(k => k.UrunId == urunId);
        if (kalem == null)
            sip.Kalemler.Add(new SiparisKalemi { UrunId = urunId, Adet = adet, BirimFiyat = urun.Fiyat });
        else
            kalem.Adet += adet;

        masa.Durum = MasaDurumu.Dolu;
        Kaydet(db);
    }

    public void KalemAdetDegistir(int kalemId, int fark)
    {
        using var db = new AppDbContext();
        var kalem = db.SiparisKalemleri.Find(kalemId);
        if (kalem == null) return;

        var sip = db.Siparisler.Include(s => s.Kalemler).First(s => s.Id == kalem.SiparisId);
        kalem.Adet += fark;

        if (kalem.Adet <= 0)
        {
            db.SiparisKalemleri.Remove(kalem);
            if (sip.Kalemler.All(k => k.Id == kalemId))
            {
                db.Siparisler.Remove(sip);
                var masa = db.Masalar.Find(sip.MasaId);
                if (masa != null) masa.Durum = MasaDurumu.Bos;
            }
        }
        Kaydet(db);
    }

    public decimal HesapKapat(int masaId)
    {
        using var db = new AppDbContext();
        var sip = db.Siparisler.Include(s => s.Kalemler)
            .FirstOrDefault(s => s.MasaId == masaId && !s.Odendi && s.KapanisZamani == null)
            ?? throw new InvalidOperationException("Bu masada açık adisyon yok.");

        decimal toplam = sip.Toplam;
        sip.Odendi = true;
        sip.KapanisZamani = DateTime.Now;

        var masa = db.Masalar.Find(masaId);
        if (masa != null) masa.Durum = MasaDurumu.Bos;

        Kaydet(db);
        return toplam;
    }

    private static void Kaydet(AppDbContext db)
    {
        try { db.SaveChanges(); }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("Kayıt sırasında hata oluştu: " + ex.InnerException?.Message, ex);
        }
    }
}