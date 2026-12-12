using System.ComponentModel;
using Microsoft.EntityFrameworkCore;
using RestoranOtomasyonu.Data;
using RestoranOtomasyonu.Models;

namespace RestoranOtomasyonu.Services;

public class UrunServisi : IUrunServisi
{
    private readonly AppDbContext _db = new();

    public BindingList<Urun> Listele()
    {
        _db.Urunler.Load();
        return _db.Urunler.Local.ToBindingList();
    }

    public List<Kategori> Kategoriler()
        => _db.Kategoriler.AsNoTracking().OrderBy(k => k.Ad).ToList();

    public void Kaydet()
    {
        try { _db.SaveChanges(); }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("Kayıt sırasında hata oluştu: " + ex.InnerException?.Message, ex);
        }
    }

    public void Sil(Urun urun)
    {
        _db.Urunler.Remove(urun);
        try { _db.SaveChanges(); }
        catch (DbUpdateException)
        {
            _db.Entry(urun).State = EntityState.Unchanged;
            throw new InvalidOperationException("Bu ürün siparişlerde kullanıldığı için silinemez.");
        }
    }

    public void Dispose() => _db.Dispose();
}