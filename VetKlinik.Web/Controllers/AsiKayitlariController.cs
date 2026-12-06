using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

// Aşı kayıtlarını Admin ve Veteriner yönetir; hayvan sahibi sadece görüntüler.
[Authorize]
public class AsiKayitlariController : Controller
{
    private readonly AppDbContext _db;
    private readonly EvcilHayvanService _hayvanlar;
    private readonly AsiService _asilar;

    public AsiKayitlariController(AppDbContext db, EvcilHayvanService hayvanlar, AsiService asilar)
    {
        _db = db;
        _hayvanlar = hayvanlar;
        _asilar = asilar;
    }

    // Erişilebilir hayvanların aşıları (opsiyonel hayvan filtresi)
    public async Task<IActionResult> Index(int? hayvanId)
    {
        var erisilebilir = _hayvanlar.ErisilebilirHayvanlar(User).Select(h => h.Id);
        var q = _db.AsiKayitlari.Include(a => a.EvcilHayvan).Where(a => erisilebilir.Contains(a.EvcilHayvanId));
        if (hayvanId.HasValue) q = q.Where(a => a.EvcilHayvanId == hayvanId);
        ViewBag.HayvanId = hayvanId;
        ViewBag.Hayvanlar = new SelectList(await _hayvanlar.ErisilebilirHayvanlar(User).OrderBy(h => h.Ad).ToListAsync(), "Id", "Ad", hayvanId);
        return View(await q.OrderBy(a => a.EvcilHayvan!.Ad).ThenByDescending(a => a.YapildigiTarih).ToListAsync());
    }

    // Hayvanın aşı takvimi (geçmiş + yaklaşan) - API/MCP ile aynı servis
    public async Task<IActionResult> Takvim(int id)
    {
        var sonuc = await _asilar.AsiTakvimiAsync(id, User);
        return sonuc.Basarili ? View(sonuc.Veri) : NotFound();
    }

    [Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public async Task<IActionResult> Create(int? hayvanId)
    {
        await ListeDoldur(hayvanId);
        return View(new AsiKaydi { EvcilHayvanId = hayvanId ?? 0, YapildigiTarih = DateOnly.FromDateTime(DateTime.Today) });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public async Task<IActionResult> Create(AsiKaydi model)
    {
        if (await _hayvanlar.BulAsync(model.EvcilHayvanId, User) is null)
            ModelState.AddModelError(nameof(model.EvcilHayvanId), "Evcil hayvan seçiniz.");
        if (!ModelState.IsValid) { await ListeDoldur(model.EvcilHayvanId); return View(model); }
        _db.AsiKayitlari.Add(model);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı eklendi.";
        return RedirectToAction(nameof(Index), new { hayvanId = model.EvcilHayvanId });
    }

    [Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public async Task<IActionResult> Edit(int id)
    {
        var a = await ErisilebilirKayit(id);
        if (a is null) return NotFound();
        await ListeDoldur(a.EvcilHayvanId);
        return View(a);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public async Task<IActionResult> Edit(int id, AsiKaydi model)
    {
        if (id != model.Id) return BadRequest();
        var a = await ErisilebilirKayit(id);
        if (a is null) return NotFound();
        if (await _hayvanlar.BulAsync(model.EvcilHayvanId, User) is null)
            ModelState.AddModelError(nameof(model.EvcilHayvanId), "Evcil hayvan seçiniz.");
        if (!ModelState.IsValid) { await ListeDoldur(model.EvcilHayvanId); return View(model); }

        a.EvcilHayvanId = model.EvcilHayvanId;
        a.AsiAdi = model.AsiAdi;
        a.YapildigiTarih = model.YapildigiTarih;
        a.SonrakiDozTarihi = model.SonrakiDozTarihi;
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index), new { hayvanId = a.EvcilHayvanId });
    }

    [Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public async Task<IActionResult> Delete(int id)
    {
        var a = await ErisilebilirKayit(id);
        return a is null ? NotFound() : View(a);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var a = await ErisilebilirKayit(id);
        if (a is null) return NotFound();
        _db.AsiKayitlari.Remove(a);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index), new { hayvanId = a.EvcilHayvanId });
    }

    private Task<AsiKaydi?> ErisilebilirKayit(int id)
    {
        var erisilebilir = _hayvanlar.ErisilebilirHayvanlar(User).Select(h => h.Id);
        return _db.AsiKayitlari.Include(a => a.EvcilHayvan).FirstOrDefaultAsync(a => a.Id == id && erisilebilir.Contains(a.EvcilHayvanId));
    }

    private async Task ListeDoldur(int? secili) =>
        ViewBag.Hayvanlar = new SelectList(await _hayvanlar.ErisilebilirHayvanlar(User).OrderBy(h => h.Ad).ToListAsync(), "Id", "Ad", secili);
}
