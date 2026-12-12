using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using RestoranOtomasyonu.Data;
using RestoranOtomasyonu.Models;

namespace RestoranOtomasyonu.Services;

public class RezervasyonServisi : IRezervasyonServisi
{
    private readonly AppDbContext _db = new();

    public BindingList<Rezervasyon> Listele()
    {
        _db.Rezervasyonlar.Load();
        return _db.Rezervasyonlar.Local.ToBindingList();
    }

    public List<Masa> Masalar()
        => _db.Masalar.AsNoTracking().OrderBy(m => m.Id).ToList();

    public void Kaydet()
    {
        try { _db.SaveChanges(); }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("Kayıt sırasında hata oluştu: " + ex.InnerException?.Message, ex);
        }
    }

    public void Sil(Rezervasyon rezervasyon)
    {
        _db.Rezervasyonlar.Remove(rezervasyon);
        _db.SaveChanges();
    }

    public void Dispose() => _db.Dispose();
}