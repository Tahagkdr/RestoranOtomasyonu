using System.ComponentModel.DataAnnotations;

namespace RestoranOtomasyonu.Models;

public class Urun : BaseEntity
{
    [Required, MaxLength(120)]
    public string Ad { get; set; } = "";

    public decimal Fiyat { get; set; }
    public bool Aktif { get; set; } = true;

    public int KategoriId { get; set; }
    public Kategori? Kategori { get; set; }
}