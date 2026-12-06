using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Api;

[ApiController]
[Route("api/randevular")]
[Authorize(Policy = "ApiKullanici")]
public class RandevularApiController : ControllerBase
{
    private readonly RandevuService _service;
    public RandevularApiController(RandevuService service) => _service = service;

    // GET /api/randevular?durum=Bekliyor
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Listele([FromQuery] RandevuDurumu? durum)
    {
        var q = _service.ErisilebilirRandevular(User);
        if (durum.HasValue) q = q.Where(r => r.Durum == durum);
        var liste = await q.OrderByDescending(r => r.Baslangic).ToListAsync();
        return Ok(liste.Select(RandevuService.DtoYap).ToList());
    }

    // GET /api/randevular/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var r = await _service.BulAsync(id, User);
        return r is null ? NotFound(new { hata = "Randevu bulunamadı." }) : Ok(RandevuService.DtoYap(r));
    }

    // POST /api/randevular  -> 201 Created veya 400 (çakışma nedeniyle)
    [HttpPost]
    public async Task<ActionResult<RandevuDto>> Olustur([FromBody] RandevuOlusturDto dto)
    {
        var sonuc = await _service.OlusturAsync(dto, User);
        if (!sonuc.Basarili) return this.HataSonucu(sonuc);
        return CreatedAtAction(nameof(Getir), new { id = sonuc.Veri!.Id }, sonuc.Veri);
    }
}
