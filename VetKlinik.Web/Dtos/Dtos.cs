using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Web.Dtos;

// API ve MCP dışarıya entity değil, bu DTO'ları döndürür.
// Böylece şifre hash'i, navigation property döngüleri vb. dışarı sızmaz.

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret);

public record VeterinerDto(int Id, string AdSoyad, string? Unvan, List<string> Uzmanliklar, List<string> Hizmetler);

public record UygunHekimDto(int VeterinerId, string AdSoyad, List<string> BosSaatler);

public record AsiDto(int Id, string AsiAdi, DateOnly YapildigiTarih, DateOnly? SonrakiDozTarihi, string Durum);

public record AsiTakvimiDto(int EvcilHayvanId, string HayvanAdi, List<AsiDto> Gecmis, List<AsiDto> Yaklasan);

public record EvcilHayvanDto(int Id, string Ad, string Tur, string? Irk, DateOnly DogumTarihi, double Kilo);

public record RandevuDto(int Id, int EvcilHayvanId, string HayvanAdi, string HizmetAdi, string VeterinerAdi,
    DateTime Baslangic, DateTime Bitis, int SureDakika, decimal Ucret, string Durum, string? MuayeneNotu);

public record HizmetRaporDto(int HizmetId, string HizmetAdi, int RandevuSayisi, int TamamlananSayisi, decimal Ciro);

public class RandevuOlusturDto
{
    [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
    [Range(1, int.MaxValue, ErrorMessage = "Evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçiniz.")]
    [Range(1, int.MaxValue, ErrorMessage = "Hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner seçiniz.")]
    [Range(1, int.MaxValue, ErrorMessage = "Veteriner seçiniz.")]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih ve saat zorunludur.")]
    [Display(Name = "Tarih / Saat")]
    public DateTime Baslangic { get; set; }

    [StringLength(500)]
    [Display(Name = "Not (isteğe bağlı)")]
    public string? SahipNotu { get; set; }
}
