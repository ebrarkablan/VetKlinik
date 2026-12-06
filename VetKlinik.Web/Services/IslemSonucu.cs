namespace VetKlinik.Web.Services;

public enum HataTuru { Yok, Gecersiz, Bulunamadi, Yetkisiz }

// Servis metotlarının ortak dönüş tipi.
// MVC, REST API ve MCP aynı sonucu kendi diline çevirir (ModelState / HTTP kodu / metin).
public class IslemSonucu<T>
{
    public bool Basarili { get; init; }
    public T? Veri { get; init; }
    public string? Hata { get; init; }
    public HataTuru HataTuru { get; init; }

    public static IslemSonucu<T> Tamam(T veri) => new() { Basarili = true, Veri = veri };
    public static IslemSonucu<T> Gecersiz(string mesaj) => new() { Hata = mesaj, HataTuru = HataTuru.Gecersiz };
    public static IslemSonucu<T> Bulunamadi(string mesaj) => new() { Hata = mesaj, HataTuru = HataTuru.Bulunamadi };
    public static IslemSonucu<T> Yetkisiz(string mesaj) => new() { Hata = mesaj, HataTuru = HataTuru.Yetkisiz };
}
