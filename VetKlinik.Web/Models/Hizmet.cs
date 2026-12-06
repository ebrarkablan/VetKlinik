using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

// Klinikte verilen hizmetler: muayene, aşı, kısırlaştırma, diş temizliği...
public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(80, MinimumLength = 2, ErrorMessage = "Hizmet adı 2-80 karakter olmalıdır.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = "";

    [StringLength(300)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 TL arasında olmalıdır.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
}
