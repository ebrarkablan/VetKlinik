using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

[Authorize(Roles = Roller.Admin)]
public class HizmetlerController : Controller
{
    private readonly AppDbContext _db;
    public HizmetlerController(AppDbContext db) => _db = db;

    [AllowAnonymous]
    public async Task<IActionResult> Index() => View(await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync());

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var h = await _db.Hizmetler.Include(x => x.Veterinerler).FirstOrDefaultAsync(x => x.Id == id);
        return h is null ? NotFound() : View(h);
    }

    public IActionResult Create() => View(new Hizmet { SureDakika = 30 });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Hizmet model)
    {
        if (await _db.Hizmetler.AnyAsync(h => h.Ad == model.Ad))
            ModelState.AddModelError(nameof(model.Ad), "Bu isimde bir hizmet zaten var.");
        if (!ModelState.IsValid) return View(model);
        _db.Hizmetler.Add(model);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var h = await _db.Hizmetler.FindAsync(id);
        return h is null ? NotFound() : View(h);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Hizmet model)
    {
        if (id != model.Id) return BadRequest();
        if (await _db.Hizmetler.AnyAsync(h => h.Ad == model.Ad && h.Id != id))
            ModelState.AddModelError(nameof(model.Ad), "Bu isimde bir hizmet zaten var.");
        if (!ModelState.IsValid) return View(model);
        _db.Update(model);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var h = await _db.Hizmetler.FindAsync(id);
        return h is null ? NotFound() : View(h);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var h = await _db.Hizmetler.FindAsync(id);
        if (h is null) return NotFound();
        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez.";
            return RedirectToAction(nameof(Index));
        }
        _db.Hizmetler.Remove(h);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }
}
