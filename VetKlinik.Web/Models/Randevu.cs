using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Models;

public enum RandevuDurumu
{
    Bekliyor = 0,
    Onaylandi = 1,
    Reddedildi = 2,
    Tamamlandi = 3,
    IptalEdildi = 4
}

public class Randevu
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Tarih / Saat")]
    public DateTime Baslangic { get; set; }

    // Hizmetin süresi ve ücreti randevu anında kopyalanır.
    // Böylece hizmetin fiyatı sonradan değişse de eski randevunun ücreti bozulmaz.
    [Display(Name = "Süre (dk)")]
    public int SureDakika { get; set; }

    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    [StringLength(500)]
    [Display(Name = "Sahibin Notu")]
    public string? SahipNotu { get; set; }

    [StringLength(2000)]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    public DateTime Bitis => Baslangic.AddMinutes(SureDakika);
}
