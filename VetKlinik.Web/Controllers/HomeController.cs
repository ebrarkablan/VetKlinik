using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;
    private readonly VeterinerService _veterinerler;

    public HomeController(AppDbContext db, VeterinerService veterinerler)
    {
        _db = db;
        _veterinerler = veterinerler;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.Klinik = await _db.Klinikler.OrderBy(k => k.Id).FirstOrDefaultAsync();
        ViewBag.Hizmetler = await _veterinerler.HizmetleriListeleAsync();
        ViewBag.Veterinerler = await _veterinerler.ListeleAsync();
        return View();
    }

    [Route("Home/Durum/{kod:int}")]
    public IActionResult Durum(int kod)
    {
        ViewBag.Kod = kod;
        return View();
    }

    public IActionResult Error() => View(model: Activity.Current?.Id ?? HttpContext.TraceIdentifier);
}
