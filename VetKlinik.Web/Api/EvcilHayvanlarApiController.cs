using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Api;

[ApiController]
[Route("api/hayvanlar")]
[Authorize(Policy = "ApiKullanici")]
public class EvcilHayvanlarApiController : ControllerBase
{
    private readonly EvcilHayvanService _hayvanlar;
    private readonly AsiService _asilar;

    public EvcilHayvanlarApiController(EvcilHayvanService hayvanlar, AsiService asilar)
    {
        _hayvanlar = hayvanlar;
        _asilar = asilar;
    }

    // GET /api/hayvanlar  -> sadece giriş yapan kullanıcının erişebildiği hayvanlar
    [HttpGet]
    public async Task<ActionResult<List<EvcilHayvanDto>>> Listele() =>
        Ok(await _hayvanlar.ErisilebilirHayvanlar(User).OrderBy(h => h.Ad)
            .Select(h => new EvcilHayvanDto(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo)).ToListAsync());

    // GET /api/hayvanlar/5/asilar -> aşı geçmişi + yaklaşan aşılar
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var sonuc = await _asilar.AsiTakvimiAsync(id, User);
        return sonuc.Basarili ? Ok(sonuc.Veri) : this.HataSonucu(sonuc);
    }
}
