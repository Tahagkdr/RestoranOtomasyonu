using RestoranOtomasyonu.Models;

namespace RestoranOtomasyonu.Data;

public static class VeriTohumlama
{
    public static void Calistir(AppDbContext db)
    {
        if (!db.Kategoriler.Any())
        {
            db.Kategoriler.AddRange(
                new Kategori { Ad = "Çorbalar" },
                new Kategori { Ad = "Ana Yemekler" },
                new Kategori { Ad = "Izgara" },
                new Kategori { Ad = "Tatlılar" },
                new Kategori { Ad = "İçecekler" });
        }

        if (!db.Masalar.Any())
        {
            for (int i = 1; i <= 12; i++)
                db.Masalar.Add(new Masa { Ad = $"Masa {i}", Kapasite = i % 3 == 0 ? 6 : (i % 2 == 0 ? 4 : 2) });
        }

        db.SaveChanges();
    }
}