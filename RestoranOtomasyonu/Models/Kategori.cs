using System.ComponentModel.DataAnnotations;

namespace RestoranOtomasyonu.Models;

public class Kategori : BaseEntity
{
    [Required, MaxLength(80)]
    public string Ad { get; set; } = "";

    public List<Urun> Urunler { get; set; } = new();
}