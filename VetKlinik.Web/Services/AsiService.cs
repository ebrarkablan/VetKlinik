using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;

namespace VetKlinik.Web.Services;

public class AsiService
{
    private readonly AppDbContext _db;
    private readonly EvcilHayvanService _hayvanlar;
    public AsiService(AppDbContext db, EvcilHayvanService hayvanlar) { _db = db; _hayvanlar = hayvanlar; }

    // Bir hayvanın aşı geçmişi ve yaklaşan aşıları (LINQ ile)
    public async Task<IslemSonucu<AsiTakvimiDto>> AsiTakvimiAsync(int hayvanId, ClaimsPrincipal user)
    {
        var hayvan = await _hayvanlar.ErisilebilirHayvanlar(user).FirstOrDefaultAsync(h => h.Id == hayvanId);
        if (hayvan is null) return IslemSonucu<AsiTakvimiDto>.Bulunamadi("Evcil hayvan bulunamadı.");

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var kayitlar = await _db.AsiKayitlari
            .Where(a => a.EvcilHayvanId == hayvanId)
            .OrderByDescending(a => a.YapildigiTarih)
            .ToListAsync();

        var gecmis = kayitlar
            .Select(a => new AsiDto(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi, "Yapıldı"))
            .ToList();

        // Yaklaşan: sonraki doz tarihi olan aşılar, en yakın tarih önce.
        var yaklasan = kayitlar
            .Where(a => a.SonrakiDozTarihi.HasValue)
            .OrderBy(a => a.SonrakiDozTarihi)
            .Select(a => new AsiDto(a.Id, a.AsiAdi, a.YapildigiTarih, a.SonrakiDozTarihi,
                a.SonrakiDozTarihi < bugun ? "Gecikti" : "Yaklaşıyor"))
            .ToList();

        return IslemSonucu<AsiTakvimiDto>.Tamam(new AsiTakvimiDto(hayvan.Id, hayvan.Ad, gecmis, yaklasan));
    }

    public async Task<IslemSonucu<AsiTakvimiDto>> AsiTakvimiAdaGoreAsync(string hayvanAdi, ClaimsPrincipal user)
    {
        var bul = await _hayvanlar.AdaGoreBulAsync(hayvanAdi, user);
        if (!bul.Basarili) return new IslemSonucu<AsiTakvimiDto> { Hata = bul.Hata, HataTuru = bul.HataTuru };
        return await AsiTakvimiAsync(bul.Veri!.Id, user);
    }
}
