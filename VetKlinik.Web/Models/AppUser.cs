using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Web.Models;

// Identity kullanıcısı: Admin, Veteriner ve Üye (hayvan sahibi) bu tabloda tutulur.
public class AppUser : IdentityUser
{
    public string AdSoyad { get; set; } = "";

    // MCP istemcisinin kullanacağı kişisel erişim anahtarının SHA-256 özeti.
    // Anahtarın kendisi veritabanında tutulmaz, sadece özeti saklanır.
    public string? McpTokenHash { get; set; }

    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
}
