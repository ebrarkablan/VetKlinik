using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

// Tek klinik üzerinde çalışılıyor; çalışma saatleri burada tanımlanır.
public class Klinik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = "";

    [StringLength(250)]
    public string? Adres { get; set; }

    [Phone(ErrorMessage = "Geçerli bir telefon giriniz.")]
    public string? Telefon { get; set; }

    [Display(Name = "Açılış Saati")]
    public TimeOnly AcilisSaati { get; set; } = new(9, 0);

    [Display(Name = "Kapanış Saati")]
    public TimeOnly KapanisSaati { get; set; } = new(18, 0);

    [Display(Name = "Pazar günü açık mı?")]
    public bool PazarAcik { get; set; }
}
