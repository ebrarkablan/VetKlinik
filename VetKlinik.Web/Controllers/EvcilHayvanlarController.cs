using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Controllers;

[Authorize]
public class EvcilHayvanlarController : Controller
{
    private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };

    private readonly AppDbContext _db;
    private readonly EvcilHayvanService _service;
    private readonly IWebHostEnvironment _env;

    public EvcilHayvanlarController(AppDbContext db, EvcilHayvanService service, IWebHostEnvironment env)
    {
        _db = db;
        _service = service;
        _env = env;
    }

    // Liste, servis üzerinden role göre filtrelenir
    public async Task<IActionResult> Index() =>
        View(await _service.ErisilebilirHayvanlar(User).Include(h => h.Sahip).OrderBy(h => h.Ad).ToListAsync());

    // id'yi değiştirip başkasının hayvanını açmaya çalışan kullanıcı 404 alır
    public async Task<IActionResult> Details(int id)
    {
        var h = await _service.BulAsync(id, User);
        if (h is null) return NotFound();
        ViewBag.Asilar = await _db.AsiKayitlari.Where(a => a.EvcilHayvanId == id).OrderByDescending(a => a.YapildigiTarih).ToListAsync();
        ViewBag.Randevular = await _db.Randevular.Include(r => r.Hizmet).Include(r => r.Veteriner)
            .Where(r => r.EvcilHayvanId == id).OrderByDescending(r => r.Baslangic).ToListAsync();
        return View(h);
    }

    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public IActionResult Create() => View(new EvcilHayvan { DogumTarihi = DateOnly.FromDateTime(DateTime.Today.AddYears(-1)) });

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Create(EvcilHayvan model, IFormFile? foto)
    {
        ModelState.Remove(nameof(model.SahipId));
        TarihKontrol(model);
        var yol = await FotoKaydet(foto);
        if (!ModelState.IsValid) return View(model);

        model.SahipId = User.KullaniciId()!; // sahip her zaman giriş yapan kullanıcıdır
        model.FotoYolu = yol;
        _db.EvcilHayvanlar.Add(model);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"{model.Ad} eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var h = await _service.SahipOlarakBulAsync(id, User);
        return h is null ? NotFound() : View(h);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, EvcilHayvan model, IFormFile? foto)
    {
        var h = await _service.SahipOlarakBulAsync(id, User);
        if (h is null) return NotFound();
        ModelState.Remove(nameof(model.SahipId));
        TarihKontrol(model);
        var yol = await FotoKaydet(foto);
        if (!ModelState.IsValid) { model.FotoYolu = h.FotoYolu; return View(model); }

        // Sadece formdaki alanları güncelle (SahipId formdan değiştirilemez)
        h.Ad = model.Ad;
        h.Tur = model.Tur;
        h.Irk = model.Irk;
        h.DogumTarihi = model.DogumTarihi;
        h.Kilo = model.Kilo;
        if (yol is not null) h.FotoYolu = yol;
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"{h.Ad} güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var h = await _service.SahipOlarakBulAsync(id, User);
        return h is null ? NotFound() : View(h);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var h = await _service.SahipOlarakBulAsync(id, User);
        if (h is null) return NotFound();
        _db.EvcilHayvanlar.Remove(h);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = $"{h.Ad} silindi.";
        return RedirectToAction(nameof(Index));
    }

    private void TarihKontrol(EvcilHayvan m)
    {
        if (m.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(m.DogumTarihi), "Doğum tarihi gelecekte olamaz.");
    }

    private async Task<string?> FotoKaydet(IFormFile? foto)
    {
        if (foto is null || foto.Length == 0) return null;
        var uzanti = Path.GetExtension(foto.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti)) { ModelState.AddModelError("FotoYolu", "Sadece jpg, png veya webp yükleyebilirsiniz."); return null; }
        if (foto.Length > 2 * 1024 * 1024) { ModelState.AddModelError("FotoYolu", "Fotoğraf en fazla 2 MB olabilir."); return null; }

        var klasor = Path.Combine(_env.WebRootPath, "uploads");
        Directory.CreateDirectory(klasor);
        var dosyaAdi = Guid.NewGuid().ToString("N") + uzanti;
        await using var akis = System.IO.File.Create(Path.Combine(klasor, dosyaAdi));
        await foto.CopyToAsync(akis);
        return "/uploads/" + dosyaAdi;
    }
}
