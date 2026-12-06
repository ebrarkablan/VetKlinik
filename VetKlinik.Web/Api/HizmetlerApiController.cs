using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Api;

[ApiController]
[Route("api/hizmetler")]
public class HizmetlerApiController : ControllerBase
{
    private readonly VeterinerService _service;
    public HizmetlerApiController(VeterinerService service) => _service = service;

    // GET /api/hizmetler
    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Listele() => Ok(await _service.HizmetleriListeleAsync());
}
