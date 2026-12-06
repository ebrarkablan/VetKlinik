using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;

namespace VetKlinik.Web.Services;

public class VeterinerService
{
    private readonly AppDbContext _db;
    public VeterinerService(AppDbContext db) => _db = db;

    // LINQ ile filtreleme: uzmanlık adına ve/veya verdiği hizmete göre
    public Task<List<VeterinerDto>> ListeleAsync(string? uzmanlik = null, int? hizmetId = null)
    {
        var q = _db.Veterinerler.AsQueryable();
        if (!string.IsNullOrWhiteSpace(uzmanlik))
            q = q.Where(v => v.Uzmanliklar.Any(u => u.Ad.ToLower().Contains(uzmanlik.ToLower())));
        if (hizmetId.HasValue)
            q = q.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));

        return q.OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerDto(v.Id, v.AdSoyad, v.Unvan,
                v.Uzmanliklar.Select(u => u.Ad).ToList(),
                v.Hizmetler.Select(h => h.Ad).ToList()))
            .ToListAsync();
    }

    public Task<List<HizmetDto>> HizmetleriListeleAsync() =>
        _db.Hizmetler.OrderBy(h => h.Ad)
            .Select(h => new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret))
            .ToListAsync();
}
