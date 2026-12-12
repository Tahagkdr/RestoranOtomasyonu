using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.EntityFrameworkCore;
using RestoranOtomasyonu.Data;
using RestoranOtomasyonu.Models;

namespace RestoranOtomasyonu.Services;

public record UrunSatiri(int Id, string Ad, decimal Fiyat, int KategoriId, string Kategori, bool Aktif, string? Gorsel);

// Yemek fotoğrafları: %LocalAppData%\RestoranOtomasyonu\gorseller klasöründe saklanır (repoya girmez)
public static class GorselDeposu
{
    private static readonly Dictionary<string, Image?> Onbellek = new();

    public static string Klasor
    {
        get
        {
            var k = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "RestoranOtomasyonu", "gorseller");
            Directory.CreateDirectory(k);
            return k;
        }
    }

    // Seçilen resmi küçültüp kopyalar, yeni dosya adını döndürür
    public static string Kaydet(string kaynakYol)
    {
        using var fs = File.OpenRead(kaynakYol);
        using var kaynak = Image.FromStream(fs);
        const float enBuyuk = 720f;
        float oran = Math.Min(1f, enBuyuk / Math.Max(kaynak.Width, kaynak.Height));
        int w = Math.Max(1, (int)(kaynak.Width * oran));
        int h = Math.Max(1, (int)(kaynak.Height * oran));

        using var kucuk = new Bitmap(w, h);
        using (var g = Graphics.FromImage(kucuk))
        {
            g.Clear(Color.White);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(kaynak, 0, 0, w, h);
        }
        string ad = Guid.NewGuid().ToString("N") + ".jpg";
        kucuk.Save(Path.Combine(Klasor, ad), ImageFormat.Jpeg);
        return ad;
    }

    public static Image? Yukle(string? ad)
    {
        if (string.IsNullOrWhiteSpace(ad)) return null;
        if (Onbellek.TryGetValue(ad, out var r)) return r;
        Image? sonuc = null;
        try
        {
            var yol = Path.Combine(Klasor, ad);
            if (File.Exists(yol))
            {
                using var fs = File.OpenRead(yol);
                using var kaynak = Image.FromStream(fs);
                sonuc = new Bitmap(kaynak);
            }
        }
        catch { sonuc = null; }
        Onbellek[ad] = sonuc;
        return sonuc;
    }

    public static void Sil(string? ad)
    {
        if (string.IsNullOrWhiteSpace(ad)) return;
        try
        {
            if (Onbellek.TryGetValue(ad, out var r)) { r?.Dispose(); Onbellek.Remove(ad); }
            var yol = Path.Combine(Klasor, ad);
            if (File.Exists(yol)) File.Delete(yol);
        }
        catch { /* dosya kullanımdaysa sessizce geç */ }
    }
}

public class UrunYonetimServisi
{
    public List<UrunSatiri> Liste()
    {
        using var db = new AppDbContext();
        var tr = StringComparer.Create(new CultureInfo("tr-TR"), true);
        return db.Urunler.AsNoTracking().Include(u => u.Kategori).ToList()
            .OrderBy(u => u.Kategori?.Ad ?? "", tr).ThenBy(u => u.Ad, tr)
            .Select(u => new UrunSatiri(u.Id, u.Ad, u.Fiyat, u.KategoriId, u.Kategori?.Ad ?? "", u.Aktif, u.GorselAdi))
            .ToList();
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

    public int Kaydet(int id, string ad, decimal fiyat, int kategoriId, bool aktif, string? gorsel)
    {
        ad = (ad ?? "").Trim();
        if (ad.Length == 0) throw new InvalidOperationException("Ürün adı boş olamaz.");
        if (fiyat <= 0) throw new InvalidOperationException("Fiyat 0'dan büyük olmalı.");

        using var db = new AppDbContext();
        if (db.Urunler.Any(u => u.Id != id && u.Ad == ad))
            throw new InvalidOperationException("Bu isimde bir ürün zaten var.");

        Urun urun;
        if (id == 0)
        {
            urun = new Urun();
            db.Urunler.Add(urun);
        }
        else
        {
            urun = db.Urunler.Find(id) ?? throw new InvalidOperationException("Ürün bulunamadı.");
        }

        urun.Ad = ad;
        urun.Fiyat = fiyat;
        urun.KategoriId = kategoriId;
        urun.Aktif = aktif;
        urun.GorselAdi = gorsel;

        try { db.SaveChanges(); }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("Kayıt sırasında hata oluştu: " + ex.InnerException?.Message, ex);
        }
        return urun.Id;
    }

    // true: silindi, false: geçmiş siparişlerde kullanıldığı için sadece pasife alındı
    public bool Sil(int id)
    {
        using var db = new AppDbContext();
        var urun = db.Urunler.Find(id);
        if (urun == null) return true;

        if (db.SiparisKalemleri.Any(k => k.UrunId == id))
        {
            urun.Aktif = false;
            db.SaveChanges();
            return false;
        }
        db.Urunler.Remove(urun);
        db.SaveChanges();
        return true;
    }

    // Klasördeki "Adana Kebap.jpg" gibi dosyaları yemek adıyla eşleştirir
    public int GorselleriEslestir(string klasor)
    {
        string[] uzantilar = { ".jpg", ".jpeg", ".png", ".bmp", ".gif" };
        var dosyalar = new Dictionary<string, string>();
        foreach (var f in Directory.GetFiles(klasor))
        {
            if (!uzantilar.Contains(Path.GetExtension(f).ToLowerInvariant())) continue;
            dosyalar.TryAdd(Normalle(Path.GetFileNameWithoutExtension(f)), f);
        }

        int sayac = 0;
        using var db = new AppDbContext();
        foreach (var urun in db.Urunler.ToList())
        {
            if (!dosyalar.TryGetValue(Normalle(urun.Ad), out var yol)) continue;
            try
            {
                var eski = urun.GorselAdi;
                urun.GorselAdi = GorselDeposu.Kaydet(yol);
                db.SaveChanges();
                GorselDeposu.Sil(eski);
                sayac++;
            }
            catch { /* bozuk dosyayı atla */ }
        }
        return sayac;
    }

    // Büyük/küçük harf, Türkçe karakter ve boşluk farkını yok sayar
    private static string Normalle(string s)
    {
        var d = s.ToLowerInvariant().Replace('ı', 'i').Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in d)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c))
                sb.Append(c);
        return sb.ToString();
    }
}