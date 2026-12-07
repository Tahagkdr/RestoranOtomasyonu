using System.ComponentModel.DataAnnotations;

namespace RestoranOtomasyonu.Models;

public class Rezervasyon : BaseEntity
{
    [Required, MaxLength(120)]
    public string MusteriAdi { get; set; } = "";

    [MaxLength(30)]
    public string? Telefon { get; set; }

    public DateTime Tarih { get; set; }
    public int KisiSayisi { get; set; } = 2;

    public int? MasaId { get; set; }
    public Masa? Masa { get; set; }
}