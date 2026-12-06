using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public class EvcilHayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Adı")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(40)]
    [Display(Name = "Türü")]
    public string Tur { get; set; } = "";

    [StringLength(60)]
    [Display(Name = "Irkı")]
    public string? Irk { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateOnly DogumTarihi { get; set; }

    [Range(0.01, 1000, ErrorMessage = "Kilo 0.01 ile 1000 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public double Kilo { get; set; }

    [Display(Name = "Fotoğraf")]
    public string? FotoYolu { get; set; }

    // Hayvan sahibi (Üye)
    public string SahipId { get; set; } = "";
    public AppUser? Sahip { get; set; }

    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
