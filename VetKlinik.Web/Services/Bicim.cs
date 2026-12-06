using System.Globalization;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

// Görünüm tarafında para/durum biçimlendirme yardımcıları
public static class Bicim
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");
    public static string Para(decimal tutar) => tutar.ToString("N2", Tr) + " ₺";
    public static string Tarih(DateTime t) => t.ToString("dd MMMM yyyy ddd, HH:mm", Tr);
    public static string Gun(DateOnly t) => t.ToString("dd.MM.yyyy", Tr);

    public static string DurumRengi(RandevuDurumu d) => d switch
    {
        RandevuDurumu.Bekliyor => "warning text-dark",
        RandevuDurumu.Onaylandi => "primary",
        RandevuDurumu.Tamamlandi => "success",
        RandevuDurumu.Reddedildi => "danger",
        _ => "secondary"
    };
}
