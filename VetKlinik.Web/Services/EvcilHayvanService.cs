using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

// "Kim hangi hayvanı görebilir?" kuralı SADECE burada yazılıdır.
// MVC, API ve MCP bu sorguyu kullandığı için, adres çubuğunda id değiştirmek işe yaramaz.
public class EvcilHayvanService
{
    private readonly AppDbContext _db;
    public EvcilHayvanService(AppDbContext db) => _db = db;

    public IQueryable<EvcilHayvan> ErisilebilirHayvanlar(ClaimsPrincipal user)
    {
        var q = _db.EvcilHayvanlar.AsQueryable();
        if (user.AdminMi()) return q;

        var userId = user.KullaniciId();
        if (user.VeterinerMi())
            // Veteriner, kendisine randevu alınmış hayvanları görebilir
            return q.Where(h => h.Randevular.Any(r => r.Veteriner!.UserId == userId));

        return q.Where(h => h.SahipId == userId);
    }

    public Task<EvcilHayvan?> BulAsync(int id, ClaimsPrincipal user) =>
        ErisilebilirHayvanlar(user).Include(h => h.Sahip).FirstOrDefaultAsync(h => h.Id == id);

    // Kullanıcı, sadece KENDİ hayvanını düzenleyebilir/silebilir (Admin hepsini)
    public Task<EvcilHayvan?> SahipOlarakBulAsync(int id, ClaimsPrincipal user)
    {
        var q = _db.EvcilHayvanlar.Where(h => h.Id == id);
        if (!user.AdminMi()) { var uid = user.KullaniciId(); q = q.Where(h => h.SahipId == uid); }
        return q.FirstOrDefaultAsync();
    }

    public async Task<IslemSonucu<EvcilHayvan>> AdaGoreBulAsync(string ad, ClaimsPrincipal user)
    {
        var adKucuk = ad.Trim().ToLower();
        var bulunanlar = await ErisilebilirHayvanlar(user).Where(h => h.Ad.ToLower() == adKucuk).ToListAsync();
        if (bulunanlar.Count == 0) return IslemSonucu<EvcilHayvan>.Bulunamadi($"'{ad}' adında size ait bir evcil hayvan bulunamadı.");
        if (bulunanlar.Count > 1) return IslemSonucu<EvcilHayvan>.Gecersiz($"'{ad}' adında birden fazla hayvan var; lütfen id ile belirtin: " + string.Join(", ", bulunanlar.Select(b => $"#{b.Id}")));
        return IslemSonucu<EvcilHayvan>.Tamam(bulunanlar[0]);
    }
}
