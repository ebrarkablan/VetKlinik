using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

[Authorize(Roles = Roller.Admin)]
public class VeterinerlerController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _userManager;

    public VeterinerlerController(AppDbContext db, UserManager<AppUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [AllowAnonymous]
    public async Task<IActionResult> Index() =>
        View(await _db.Veterinerler.Include(v => v.Uzmanliklar).Include(v => v.Hizmetler).OrderBy(v => v.AdSoyad).ToListAsync());

    [AllowAnonymous]
    public async Task<IActionResult> Details(int id)
    {
        var v = await _db.Veterinerler
            .Include(x => x.Uzmanliklar).Include(x => x.Hizmetler).Include(x => x.Musaitlikler).Include(x => x.User)
            .FirstOrDefaultAsync(x => x.Id == id);
        return v is null ? NotFound() : View(v);
    }

    public async Task<IActionResult> Create() => View(await ListeleriDoldur(new VeterinerFormVM()));

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormVM vm)
    {
        if (string.IsNullOrWhiteSpace(vm.Email)) ModelState.AddModelError(nameof(vm.Email), "Giriş e-postası zorunludur.");
        if (string.IsNullOrWhiteSpace(vm.Sifre) || vm.Sifre.Length < 3) ModelState.AddModelError(nameof(vm.Sifre), "Şifre en az 3 karakter olmalıdır.");
        if (!ModelState.IsValid) return View(await ListeleriDoldur(vm));

        // Hekim için Veteriner rolünde bir giriş hesabı açılır
        var user = new AppUser { UserName = vm.Email, Email = vm.Email, AdSoyad = vm.AdSoyad, EmailConfirmed = true };
        var sonuc = await _userManager.CreateAsync(user, vm.Sifre!);
        if (!sonuc.Succeeded)
        {
            foreach (var e in sonuc.Errors) ModelState.AddModelError("", e.Description);
            return View(await ListeleriDoldur(vm));
        }
        await _userManager.AddToRoleAsync(user, Roller.Veteriner);

        var vet = new Veteriner { AdSoyad = vm.AdSoyad, Unvan = vm.Unvan, Telefon = vm.Telefon, UserId = user.Id };
        await IliskileriAyarla(vet, vm);
        _db.Veterinerler.Add(vet);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Veteriner eklendi. Şimdi müsaitlik saatlerini tanımlayın.";
        return RedirectToAction("Index", "Musaitlikler", new { veterinerId = vet.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var v = await _db.Veterinerler.Include(x => x.Uzmanliklar).Include(x => x.Hizmetler).Include(x => x.User)
            .FirstOrDefaultAsync(x => x.Id == id);
        if (v is null) return NotFound();
        var vm = new VeterinerFormVM
        {
            Id = v.Id, AdSoyad = v.AdSoyad, Unvan = v.Unvan, Telefon = v.Telefon, Email = v.User?.Email,
            SeciliUzmanliklar = v.Uzmanliklar.Select(u => u.Id).ToList(),
            SeciliHizmetler = v.Hizmetler.Select(h => h.Id).ToList()
        };
        return View(await ListeleriDoldur(vm));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormVM vm)
    {
        if (id != vm.Id) return BadRequest();
        var v = await _db.Veterinerler.Include(x => x.Uzmanliklar).Include(x => x.Hizmetler).FirstOrDefaultAsync(x => x.Id == id);
        if (v is null) return NotFound();
        if (!ModelState.IsValid) return View(await ListeleriDoldur(vm));

        v.AdSoyad = vm.AdSoyad;
        v.Unvan = vm.Unvan;
        v.Telefon = vm.Telefon;
        await IliskileriAyarla(v, vm);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Veteriner güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var v = await _db.Veterinerler.Include(x => x.Uzmanliklar).FirstOrDefaultAsync(x => x.Id == id);
        return v is null ? NotFound() : View(v);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var v = await _db.Veterinerler.FindAsync(id);
        if (v is null) return NotFound();
        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = "Randevusu bulunan veteriner silinemez.";
            return RedirectToAction(nameof(Index));
        }
        var userId = v.UserId;
        _db.Veterinerler.Remove(v);
        await _db.SaveChangesAsync();
        if (userId is not null && await _userManager.FindByIdAsync(userId) is { } user) await _userManager.DeleteAsync(user);
        TempData["Mesaj"] = "Veteriner silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task IliskileriAyarla(Veteriner v, VeterinerFormVM vm)
    {
        v.Uzmanliklar.Clear();
        foreach (var u in await _db.UzmanlikAlanlari.Where(u => vm.SeciliUzmanliklar.Contains(u.Id)).ToListAsync()) v.Uzmanliklar.Add(u);
        v.Hizmetler.Clear();
        foreach (var h in await _db.Hizmetler.Where(h => vm.SeciliHizmetler.Contains(h.Id)).ToListAsync()) v.Hizmetler.Add(h);
    }

    private async Task<VeterinerFormVM> ListeleriDoldur(VeterinerFormVM vm)
    {
        vm.TumUzmanliklar = await _db.UzmanlikAlanlari.OrderBy(u => u.Ad)
            .Select(u => new SelectListItem(u.Ad, u.Id.ToString(), vm.SeciliUzmanliklar.Contains(u.Id))).ToListAsync();
        vm.TumHizmetler = await _db.Hizmetler.OrderBy(h => h.Ad)
            .Select(h => new SelectListItem(h.Ad, h.Id.ToString(), vm.SeciliHizmetler.Contains(h.Id))).ToListAsync();
        return vm;
    }
}
