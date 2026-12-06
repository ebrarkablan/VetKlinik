using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

// "Authorization: Bearer vk_xxx" başlığıyla gelen istekleri doğrular.
// MCP istemcisi (Claude Desktop, VS Code, MCP Inspector) ve REST API çağrıları bu yolla kimlik kazanır.
public class ApiTokenAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SemaAdi = "ApiToken";

    private readonly UserManager<AppUser> _userManager;
    private readonly IUserClaimsPrincipalFactory<AppUser> _principalFactory;

    public ApiTokenAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder,
        UserManager<AppUser> userManager, IUserClaimsPrincipalFactory<AppUser> principalFactory)
        : base(options, logger, encoder)
    {
        _userManager = userManager;
        _principalFactory = principalFactory;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? header = Request.Headers.Authorization;
        if (string.IsNullOrEmpty(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var token = header["Bearer ".Length..].Trim();
        var hash = TokenService.Hashle(token);
        var user = await _userManager.Users.FirstOrDefaultAsync(u => u.McpTokenHash == hash);
        if (user is null) return AuthenticateResult.Fail("Geçersiz erişim anahtarı.");

        // Kullanıcının rolleri de claim olarak eklenir (Admin/Veteriner/Uye)
        var principal = await _principalFactory.CreateAsync(user);
        return AuthenticateResult.Success(new AuthenticationTicket(principal, SemaAdi));
    }
}

public class TokenService
{
    private readonly UserManager<AppUser> _userManager;
    public TokenService(UserManager<AppUser> userManager) => _userManager = userManager;

    public static string Hashle(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    // Yeni anahtar üretir, veritabanına sadece özetini yazar, anahtarı bir kez kullanıcıya gösteririz.
    public async Task<string> YeniTokenUretAsync(AppUser user)
    {
        var token = "vk_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLower();
        user.McpTokenHash = Hashle(token);
        await _userManager.UpdateAsync(user);
        return token;
    }
}
