using RestoranOtomasyonu.Models;

namespace RestoranOtomasyonu.Data;

public static class VeriTohumlama
{
    public static void Calistir(AppDbContext db)
    {
        if (db.Kategoriler.Any()) return;

        db.Kategoriler.AddRange(
            new Kategori { Ad = "Çorbalar" },
            new Kategori { Ad = "Ana Yemekler" },
            new Kategori { Ad = "Izgara" },
            new Kategori { Ad = "Tatlılar" },
            new Kategori { Ad = "İçecekler" });
        db.SaveChanges();
    }
}