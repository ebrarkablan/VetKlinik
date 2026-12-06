using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Api;

[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController : ControllerBase
{
    private readonly VeterinerService _veterinerler;
    private readonly RandevuService _randevular;

    public VeterinerlerApiController(VeterinerService veterinerler, RandevuService randevular)
    {
        _veterinerler = veterinerler;
        _randevular = randevular;
    }

    // GET /api/veterinerler?uzmanlik=cerrahi&hizmetId=3
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele([FromQuery] string? uzmanlik, [FromQuery] int? hizmetId)
        => Ok(await _veterinerler.ListeleAsync(uzmanlik, hizmetId));

    // GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-01
    // Belirli bir tarihte, seçilen hizmet için uygun hekimleri ve boş saatlerini getirir.
    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunHekimDto>>> Uygun([FromQuery] int hizmetId, [FromQuery] DateOnly tarih, [FromQuery] int? veterinerId)
    {
        if (hizmetId <= 0) return BadRequest(new { hata = "hizmetId zorunludur." });
        var sonuc = await _randevular.UygunSaatlerAsync(hizmetId, tarih, veterinerId);
        if (!sonuc.Basarili) return NotFound(new { hata = sonuc.Hata });
        return Ok(sonuc.Veri);
    }
}
