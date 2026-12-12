using System.ComponentModel;
using RestoranOtomasyonu.Models;

namespace RestoranOtomasyonu.Services;

public interface IUrunServisi : IDisposable
{
    BindingList<Urun> Listele();
    List<Kategori> Kategoriler();
    void Kaydet();
    void Sil(Urun urun);
}