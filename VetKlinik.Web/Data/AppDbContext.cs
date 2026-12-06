using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Data;

public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<UzmanlikAlani> UzmanlikAlanlari => Set<UzmanlikAlani>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<Musaitlik> Musaitlikler => Set<Musaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // Veteriner <-> Hizmet ve Veteriner <-> Uzmanlık çoka-çok
        b.Entity<Veteriner>().HasMany(v => v.Hizmetler).WithMany(h => h.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));
        b.Entity<Veteriner>().HasMany(v => v.Uzmanliklar).WithMany(u => u.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));

        b.Entity<Veteriner>().HasOne(v => v.User).WithMany()
            .HasForeignKey(v => v.UserId).OnDelete(DeleteBehavior.SetNull);

        b.Entity<EvcilHayvan>().HasOne(e => e.Sahip).WithMany(u => u.EvcilHayvanlar)
            .HasForeignKey(e => e.SahipId).OnDelete(DeleteBehavior.Cascade);

        // Randevusu olan hizmet veya veteriner yanlışlıkla silinemesin
        b.Entity<Randevu>().HasOne(r => r.Hizmet).WithMany()
            .HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(r => r.Veteriner).WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(r => r.EvcilHayvan).WithMany(e => e.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<Randevu>().HasIndex(r => new { r.VeterinerId, r.Baslangic });

        // SQLite decimal'i doğrudan desteklemediği için double olarak saklıyoruz
        b.Entity<Hizmet>().Property(h => h.Ucret).HasConversion<double>();
        b.Entity<Randevu>().Property(r => r.Ucret).HasConversion<double>();
    }
}
