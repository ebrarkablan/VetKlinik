using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

// Tek klinik: bilgileri ve çalışma saatleri düzenlenir
[Authorize(Roles = Roller.Admin)]
public class KlinikController : Controller
{
    private readonly AppDbContext _db;
    public KlinikController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Edit() => View(await _db.Klinikler.OrderBy(k => k.Id).FirstAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Klinik model)
    {
        if (model.KapanisSaati <= model.AcilisSaati)
            ModelState.AddModelError(nameof(model.KapanisSaati), "Kapanış saati açılıştan sonra olmalıdır.");
        if (!ModelState.IsValid) return View(model);

        _db.Update(model);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Edit));
    }
}
