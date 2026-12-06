using System.Security.Claims;

namespace VetKlinik.Web.Services;

public static class KullaniciExtensions
{
    public static string? KullaniciId(this ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier);
    public static bool AdminMi(this ClaimsPrincipal user) => user.IsInRole(Roller.Admin);
    public static bool VeterinerMi(this ClaimsPrincipal user) => user.IsInRole(Roller.Veteriner);
}
