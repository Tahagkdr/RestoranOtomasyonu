namespace RestoranOtomasyonu.Models;

public class Siparis : BaseEntity
{
    public int MasaId { get; set; }
    public Masa? Masa { get; set; }

    public DateTime AcilisZamani { get; set; } = DateTime.Now;
    public DateTime? KapanisZamani { get; set; }
    public bool Odendi { get; set; }

    public List<SiparisKalemi> Kalemler { get; set; } = new();

    public decimal Toplam => Kalemler.Sum(k => k.Adet * k.BirimFiyat);
}