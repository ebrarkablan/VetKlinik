using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Api;

public static class ApiSonucExtensions
{
    // Servis hatasını doğru HTTP durum koduna çevirir
    public static ActionResult HataSonucu<T>(this ControllerBase c, IslemSonucu<T> s) => s.HataTuru switch
    {
        HataTuru.Bulunamadi => c.NotFound(new { hata = s.Hata }),
        HataTuru.Yetkisiz => c.StatusCode(StatusCodes.Status403Forbidden, new { hata = s.Hata }),
        _ => c.BadRequest(new { hata = s.Hata })
    };
}
