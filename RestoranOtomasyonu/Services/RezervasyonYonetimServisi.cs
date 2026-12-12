using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.EntityFrameworkCore;
using RestoranOtomasyonu.Data;
using RestoranOtomasyonu.Models;

namespace RestoranOtomasyonu.Services;

public record RezervasyonKaydi(int Id, string Musteri, string Telefon, DateTime Tarih, int KisiSayisi, int? MasaId, string MasaAdi);

public record MasaSecenegi(int Id, string Ad, int Kapasite)
{
    public string Gorunen => $"{Ad} ({Kapasite} kişilik)";
}

public class RezervasyonYonetimServisi
{
    public List<RezervasyonKaydi> Liste()
    {
        using var db = new AppDbContext();
        return db.Rezervasyonlar.AsNoTracking().Include(r => r.Masa).ToList()
            .OrderBy(r => r.Tarih)
            .Select(r => new RezervasyonKaydi(r.Id, r.MusteriAdi, r.Telefon ?? "", r.Tarih, r.KisiSayisi,
                r.MasaId, r.Masa?.Ad ?? "Masa atanmadı"))
            .ToList();
    }

    public List<MasaSecenegi> Masalar()
    {
        using var db = new AppDbContext();
        return db.Masalar.AsNoTracking().OrderBy(m => m.Id).ToList()
            .Select(m => new MasaSecenegi(m.Id, m.Ad, m.Kapasite))
            .ToList();
    }

    public int Kaydet(int id, string musteri, string telefon, DateTime tarih, int kisi, int masaId)
    {
        musteri = (musteri ?? "").Trim();
        telefon = (telefon ?? "").Trim();
        if (musteri.Length == 0) throw new InvalidOperationException("Müşteri adı boş olamaz.");
        if (kisi < 1) throw new InvalidOperationException("Kişi sayısı en az 1 olmalı.");

        using var db = new AppDbContext();
        var masa = db.Masalar.Find(masaId) ?? throw new InvalidOperationException("Masa bulunamadı.");
        if (kisi > masa.Kapasite)
            throw new InvalidOperationException($"{masa.Ad} en fazla {masa.Kapasite} kişilik.");

        Rezervasyon? mevcut = null;
        if (id != 0)
        {
            mevcut = db.Rezervasyonlar.Find(id) ?? throw new InvalidOperationException("Rezervasyon bulunamadı.");
            if (mevcut.Tarih != tarih && tarih < DateTime.Now)
                throw new InvalidOperationException("Geçmiş bir tarihe rezervasyon yapılamaz.");
        }
        else if (tarih < DateTime.Now)
        {
            throw new InvalidOperationException("Geçmiş bir tarihe rezervasyon yapılamaz.");
        }

        bool cakisma = db.Rezervasyonlar.Where(x => x.Id != id && x.MasaId == masaId).ToList()
            .Any(x => Math.Abs((x.Tarih - tarih).TotalHours) < 2);
        if (cakisma)
            throw new InvalidOperationException($"{masa.Ad} bu saatte başka bir rezervasyona ayrılmış (2 saat arayla rezervasyon alınır).");

        var rez = mevcut ?? new Rezervasyon();
        rez.MusteriAdi = musteri;
        rez.Telefon = telefon;
        rez.Tarih = tarih;
        rez.KisiSayisi = kisi;
        rez.MasaId = masaId;
        if (mevcut == null) db.Rezervasyonlar.Add(rez);

        try { db.SaveChanges(); }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("Kayıt sırasında hata oluştu: " + ex.InnerException?.Message, ex);
        }
        return rez.Id;
    }

    public void Sil(int id)
    {
        using var db = new AppDbContext();
        var rez = db.Rezervasyonlar.Find(id);
        if (rez == null) return;
        db.Rezervasyonlar.Remove(rez);
        db.SaveChanges();
    }

    // Excel'in açabildiği CSV dosyası
    public void DisaAktar(string yol, IEnumerable<RezervasyonKaydi> liste)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Müşteri;Telefon;Tarih;Saat;Kişi;Masa");
        foreach (var r in liste)
        {
            sb.AppendLine(string.Join(";", new[]
            {
                Csv(r.Musteri), Csv(r.Telefon),
                r.Tarih.ToString("dd.MM.yyyy"), r.Tarih.ToString("HH:mm"),
                r.KisiSayisi.ToString(), Csv(r.MasaAdi)
            }));
        }
        File.WriteAllText(yol, sb.ToString(), new UTF8Encoding(true));
    }

    private static string Csv(string? s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";

    // Demo için: tablo boşsa örnek rezervasyonlar ekler
    public void OrnekVeriEkle()
    {
        using var db = new AppDbContext();
        if (db.Rezervasyonlar.Any()) return;
        var masalar = db.Masalar.OrderBy(m => m.Id).ToList();
        if (masalar.Count == 0) return;

        var bugun = DateTime.Today;
        var ornek = new (string Ad, string Tel, int Gun, int Saat, int Dk, int Kisi)[]
        {
            ("Ahmet Yılmaz", "0532 111 22 33", 0, 19, 30, 4),
            ("Elif Demir", "0533 222 33 44", 0, 20, 0, 2),
            ("Mehmet Kaya", "0535 333 44 55", 1, 13, 0, 6),
            ("Ayşe Çelik", "0536 444 55 66", 1, 20, 30, 3),
            ("Can Öztürk", "0537 555 66 77", 2, 19, 0, 5),
            ("Zeynep Arslan", "0538 666 77 88", 3, 21, 0, 2),
            ("Burak Şahin", "0539 777 88 99", -1, 20, 0, 4),
        };

        int sira = 0;
        foreach (var o in ornek)
        {
            var uygun = masalar.Where(m => m.Kapasite >= o.Kisi).ToList();
            if (uygun.Count == 0) continue;
            var masa = uygun[sira++ % uygun.Count];
            db.Rezervasyonlar.Add(new Rezervasyon
            {
                MusteriAdi = o.Ad,
                Telefon = o.Tel,
                Tarih = bugun.AddDays(o.Gun).AddHours(o.Saat).AddMinutes(o.Dk),
                KisiSayisi = o.Kisi,
                MasaId = masa.Id
            });
        }
        db.SaveChanges();
    }
}