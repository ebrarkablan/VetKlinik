using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

[Authorize(Roles = Roller.Admin)]
public class UzmanlikAlanlariController : Controller
{
    private readonly AppDbContext _db;
    public UzmanlikAlanlariController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index() =>
        View(await _db.UzmanlikAlanlari.Include(u => u.Veterinerler).OrderBy(u => u.Ad).ToListAsync());

    public IActionResult Create() => View(new UzmanlikAlani());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UzmanlikAlani model)
    {
        if (!ModelState.IsValid) return View(model);
        _db.Add(model);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var u = await _db.UzmanlikAlanlari.FindAsync(id);
        return u is null ? NotFound() : View(u);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UzmanlikAlani model)
    {
        if (id != model.Id) return BadRequest();
        if (!ModelState.IsValid) return View(model);
        _db.Update(model);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var u = await _db.UzmanlikAlanlari.FindAsync(id);
        if (u is null) return NotFound();
        _db.Remove(u);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
