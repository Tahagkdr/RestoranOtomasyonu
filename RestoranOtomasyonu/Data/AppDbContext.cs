using Microsoft.EntityFrameworkCore;
using RestoranOtomasyonu.Models;
using System.IO;

namespace RestoranOtomasyonu.Data;

public class AppDbContext : DbContext
{
    public DbSet<Kategori> Kategoriler => Set<Kategori>();
    public DbSet<Urun> Urunler => Set<Urun>();
    public DbSet<Masa> Masalar => Set<Masa>();
    public DbSet<Siparis> Siparisler => Set<Siparis>();
    public DbSet<SiparisKalemi> SiparisKalemleri => Set<SiparisKalemi>();
    public DbSet<Rezervasyon> Rezervasyonlar => Set<Rezervasyon>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        var klasor = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RestoranOtomasyonu");
        Directory.CreateDirectory(klasor);

        options.UseSqlite($"Data Source={Path.Combine(klasor, "restoran.db")}");
    }
    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
        => builder.Properties<decimal>().HavePrecision(18, 2);

    protected override void OnModelCreating(ModelBuilder b)
    {
        // Geçmiş siparişler bozulmasın diye bağlı kayıtlar silinirken engelle
        b.Entity<Siparis>().HasOne(s => s.Masa).WithMany().HasForeignKey(s => s.MasaId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<SiparisKalemi>().HasOne(k => k.Urun).WithMany().HasForeignKey(k => k.UrunId).OnDelete(DeleteBehavior.Restrict);
    }
}