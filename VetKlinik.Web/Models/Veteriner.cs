using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = "";

    [StringLength(50)]
    [Display(Name = "Unvan")]
    public string? Unvan { get; set; } = "Vet. Hek.";

    [Phone(ErrorMessage = "Geçerli bir telefon giriniz.")]
    public string? Telefon { get; set; }

    // Veterinerin giriş yaptığı Identity hesabı (Veteriner rolünde)
    public string? UserId { get; set; }
    public AppUser? User { get; set; }

    // Çoka-çok ilişkiler (EF Core ara tabloları kendisi oluşturur)
    public ICollection<UzmanlikAlani> Uzmanliklar { get; set; } = new List<UzmanlikAlani>();
    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();

    public ICollection<Musaitlik> Musaitlikler { get; set; } = new List<Musaitlik>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
