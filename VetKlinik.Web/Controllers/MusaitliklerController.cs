using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

// Hekimlerin haftalık müsaitlik saatleri
[Authorize(Roles = Roller.Admin)]
public class MusaitliklerController : Controller
{
    private readonly AppDbContext _db;
    public MusaitliklerController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(int? veterinerId)
    {
        var q = _db.Musaitlikler.Include(m => m.Veteriner).AsQueryable();
        if (veterinerId.HasValue) q = q.Where(m => m.VeterinerId == veterinerId);
        ViewBag.VeterinerId = veterinerId;
        ViewBag.Veterinerler = new SelectList(await _db.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync(), "Id", "AdSoyad", veterinerId);
        var liste = await q.ToListAsync();
        // Pazartesi ilk gün olacak şekilde sırala
        return View(liste.OrderBy(m => m.Veteriner!.AdSoyad).ThenBy(m => ((int)m.Gun + 6) % 7).ThenBy(m => m.Baslangic).ToList());
    }

    public async Task<IActionResult> Create(int? veterinerId)
    {
        await ListeDoldur(veterinerId);
        return View(new Musaitlik { VeterinerId = veterinerId ?? 0, Gun = DayOfWeek.Monday, Baslangic = new(9, 0), Bitis = new(17, 0) });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Musaitlik model)
    {
        await CakismaKontrol(model);
        if (!ModelState.IsValid) { await ListeDoldur(model.VeterinerId); return View(model); }
        _db.Add(model);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Müsaitlik eklendi.";
        return RedirectToAction(nameof(Index), new { veterinerId = model.VeterinerId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var m = await _db.Musaitlikler.FindAsync(id);
        if (m is null) return NotFound();
        await ListeDoldur(m.VeterinerId);
        return View(m);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Musaitlik model)
    {
        if (id != model.Id) return BadRequest();
        await CakismaKontrol(model);
        if (!ModelState.IsValid) { await ListeDoldur(model.VeterinerId); return View(model); }
        _db.Update(model);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Müsaitlik güncellendi.";
        return RedirectToAction(nameof(Index), new { veterinerId = model.VeterinerId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var m = await _db.Musaitlikler.FindAsync(id);
        if (m is null) return NotFound();
        _db.Remove(m);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Müsaitlik silindi.";
        return RedirectToAction(nameof(Index), new { veterinerId = m.VeterinerId });
    }

    // Aynı hekimin aynı gündeki aralıkları üst üste binmesin
    private async Task CakismaKontrol(Musaitlik m)
    {
        var digerleri = await _db.Musaitlikler.Where(x => x.VeterinerId == m.VeterinerId && x.Gun == m.Gun && x.Id != m.Id).ToListAsync();
        if (digerleri.Any(x => x.Baslangic < m.Bitis && m.Baslangic < x.Bitis))
            ModelState.AddModelError("", "Bu aralık hekimin aynı gündeki başka bir müsaitlik aralığıyla çakışıyor.");
        if (!await _db.Veterinerler.AnyAsync(v => v.Id == m.VeterinerId))
            ModelState.AddModelError(nameof(m.VeterinerId), "Veteriner seçiniz.");
    }

    private async Task ListeDoldur(int? seciliVet)
    {
        ViewBag.Veterinerler = new SelectList(await _db.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync(), "Id", "AdSoyad", seciliVet);
        ViewBag.Gunler = Gunler.SelectList();
    }
}

public static class Gunler
{
    public static readonly DayOfWeek[] Sirali =
        { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday };

    public static string Ad(DayOfWeek g) => g switch
    {
        DayOfWeek.Monday => "Pazartesi", DayOfWeek.Tuesday => "Salı", DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe", DayOfWeek.Friday => "Cuma", DayOfWeek.Saturday => "Cumartesi", _ => "Pazar"
    };

    public static SelectList SelectList() =>
        new(Sirali.Select(g => new { Deger = (int)g, Ad = Ad(g) }), "Deger", "Ad");
}
