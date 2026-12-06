using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

public class RaporService
{
    private readonly AppDbContext _db;
    public RaporService(AppDbContext db) => _db = db;

    // Hizmet türüne göre randevu sayısı ve ciro (sadece tamamlanan randevular ciroya girer)
    public async Task<List<HizmetRaporDto>> HizmetCiroRaporuAsync(DateOnly? baslangic, DateOnly? bitis)
    {
        var q = _db.Randevular.AsQueryable();
        if (baslangic.HasValue) { var b = baslangic.Value.ToDateTime(TimeOnly.MinValue); q = q.Where(r => r.Baslangic >= b); }
        if (bitis.HasValue) { var s = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue); q = q.Where(r => r.Baslangic < s); }

        // GroupBy SQL'de çalışsın diye önce basit alanları çekiyoruz
        var satirlar = await q
            .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi)
            .Select(r => new { r.HizmetId, HizmetAdi = r.Hizmet!.Ad, r.Durum, r.Ucret })
            .ToListAsync();

        return satirlar
            .GroupBy(r => new { r.HizmetId, r.HizmetAdi })
            .Select(g => new HizmetRaporDto(
                g.Key.HizmetId,
                g.Key.HizmetAdi,
                g.Count(),
                g.Count(x => x.Durum == RandevuDurumu.Tamamlandi),
                g.Where(x => x.Durum == RandevuDurumu.Tamamlandi).Sum(x => x.Ucret)))
            .OrderByDescending(x => x.Ciro).ThenByDescending(x => x.RandevuSayisi)
            .ToList();
    }
}
