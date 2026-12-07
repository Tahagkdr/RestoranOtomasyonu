using System.ComponentModel.DataAnnotations;

namespace RestoranOtomasyonu.Models;

public enum MasaDurumu { Bos, Dolu, Rezerve }

public class Masa : BaseEntity
{
    [Required, MaxLength(40)]
    public string Ad { get; set; } = "";

    public int Kapasite { get; set; } = 4;
    public MasaDurumu Durum { get; set; } = MasaDurumu.Bos;
}