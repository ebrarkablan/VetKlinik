using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Api;

[ApiController]
[Route("api/raporlar")]
[Authorize(Policy = "ApiKullanici", Roles = Roller.Admin)]
public class RaporlarApiController : ControllerBase
{
    private readonly RaporService _service;
    public RaporlarApiController(RaporService service) => _service = service;

    // GET /api/raporlar/hizmet-ciro?baslangic=2026-01-01&bitis=2026-12-31
    [HttpGet("hizmet-ciro")]
    public async Task<ActionResult<List<HizmetRaporDto>>> HizmetCiro([FromQuery] DateOnly? baslangic, [FromQuery] DateOnly? bitis)
    {
        if (baslangic.HasValue && bitis.HasValue && bitis < baslangic)
            return BadRequest(new { hata = "Bitiş tarihi başlangıçtan önce olamaz." });
        return Ok(await _service.HizmetCiroRaporuAsync(baslangic, bitis));
    }
}
