using System.ComponentModel;
using RestoranOtomasyonu.Models;

namespace RestoranOtomasyonu.Services;

public interface IRezervasyonServisi : IDisposable
{
    BindingList<Rezervasyon> Listele();
    List<Masa> Masalar();
    void Kaydet();
    void Sil(Rezervasyon rezervasyon);
}