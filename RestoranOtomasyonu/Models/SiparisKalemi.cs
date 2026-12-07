namespace RestoranOtomasyonu.Models;

public class SiparisKalemi : BaseEntity
{
    public int SiparisId { get; set; }

    public int UrunId { get; set; }
    public Urun? Urun { get; set; }

    public int Adet { get; set; } = 1;
    public decimal BirimFiyat { get; set; }
}