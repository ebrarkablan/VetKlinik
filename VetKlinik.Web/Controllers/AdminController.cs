using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

[Authorize(Roles = Roller.Admin)]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly RaporService _rapor;

    public AdminController(AppDbContext db, RaporService rapor)
    {
        _db = db;
        _rapor = rapor;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.HizmetSayisi = await _db.Hizmetler.CountAsync();
        ViewBag.VeterinerSayisi = await _db.Veterinerler.CountAsync();
        ViewBag.HayvanSayisi = await _db.EvcilHayvanlar.CountAsync();
        ViewBag.BekleyenSayisi = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor);
        ViewBag.Bekleyenler = await _db.Randevular
            .Include(r => r.EvcilHayvan).Include(r => r.Hizmet).Include(r => r.Veteriner)
            .Where(r => r.Durum == RandevuDurumu.Bekliyor)
            .OrderBy(r => r.Baslangic).Take(10).ToListAsync();
        return View();
    }

    public async Task<IActionResult> Rapor(DateOnly? baslangic, DateOnly? bitis)
    {
        ViewBag.Baslangic = baslangic;
        ViewBag.Bitis = bitis;
        return View(await _rapor.HizmetCiroRaporuAsync(baslangic, bitis));
    }
}
