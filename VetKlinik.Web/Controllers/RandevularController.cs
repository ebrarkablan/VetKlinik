using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

[Authorize]
public class RandevularController : Controller
{
    private readonly AppDbContext _db;
    private readonly RandevuService _service;
    private readonly EvcilHayvanService _hayvanlar;

    public RandevularController(AppDbContext db, RandevuService service, EvcilHayvanService hayvanlar)
    {
        _db = db;
        _service = service;
        _hayvanlar = hayvanlar;
    }

    // Rol bazlı liste: Admin hepsi, Veteriner kendisine alınanlar, Üye kendi hayvanlarınınki
    public async Task<IActionResult> Index(RandevuDurumu? durum)
    {
        var q = _service.ErisilebilirRandevular(User);
        if (durum.HasValue) q = q.Where(r => r.Durum == durum);
        ViewBag.Durum = durum;
        return View(await q.OrderByDescending(r => r.Baslangic).ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var r = await _service.BulAsync(id, User);
        return r is null ? NotFound() : View(r);
    }

    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Create(int? hayvanId)
    {
        await ListeleriDoldur();
        return View(new RandevuOlusturDto { EvcilHayvanId = hayvanId ?? 0, Baslangic = DateTime.Today.AddDays(1).AddHours(10) });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Create(RandevuOlusturDto dto)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await _service.OlusturAsync(dto, User);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Randevunuz oluşturuldu ve onay bekliyor.";
                return RedirectToAction(nameof(Details), new { id = sonuc.Veri!.Id });
            }
            // Çakışma / müsaitlik hatası kullanıcıya gösterilir
            ModelState.AddModelError("", sonuc.Hata!);
        }
        await ListeleriDoldur();
        return View(dto);
    }

    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Edit(int id)
    {
        var r = await _service.BulAsync(id, User);
        if (r is null) return NotFound();
        await ListeleriDoldur();
        ViewBag.RandevuId = id;
        return View(new RandevuOlusturDto
        {
            EvcilHayvanId = r.EvcilHayvanId, HizmetId = r.HizmetId, VeterinerId = r.VeterinerId,
            Baslangic = r.Baslangic, SahipNotu = r.SahipNotu
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Edit(int id, RandevuOlusturDto dto)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await _service.GuncelleAsync(id, dto, User);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Randevu güncellendi.";
                return RedirectToAction(nameof(Details), new { id });
            }
            if (sonuc.HataTuru == HataTuru.Bulunamadi) return NotFound();
            ModelState.AddModelError("", sonuc.Hata!);
        }
        await ListeleriDoldur();
        ViewBag.RandevuId = id;
        return View(dto);
    }

    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var r = await _service.BulAsync(id, User);
        return r is null ? NotFound() : View(r);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var r = await _db.Randevular.FindAsync(id);
        if (r is null) return NotFound();
        _db.Randevular.Remove(r);
        await _db.SaveChangesAsync();
        TempData["Mesaj"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---- Onay mekanizması ----
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public Task<IActionResult> Onayla(int id) => DurumDegistir(id, RandevuDurumu.Onaylandi, "Randevu onaylandı.");

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public Task<IActionResult> Reddet(int id) => DurumDegistir(id, RandevuDurumu.Reddedildi, "Randevu reddedildi.");

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Iptal(int id) => DurumDegistir(id, RandevuDurumu.IptalEdildi, "Randevu iptal edildi.");

    // Tamamlanan randevu için hekim muayene notu girer
    [Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public async Task<IActionResult> Tamamla(int id)
    {
        var r = await _service.BulAsync(id, User);
        if (r is null) return NotFound();
        return View(new TamamlaVM
        {
            RandevuId = id, MuayeneNotu = r.MuayeneNotu ?? "",
            Ozet = $"{r.EvcilHayvan!.Ad} - {r.Hizmet!.Ad} - {r.Baslangic:dd.MM.yyyy HH:mm}"
        });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = Roller.AdminVeyaVeteriner)]
    public async Task<IActionResult> Tamamla(TamamlaVM vm)
    {
        if (!ModelState.IsValid) return View(vm);
        var sonuc = await _service.DurumDegistirAsync(vm.RandevuId, RandevuDurumu.Tamamlandi, User, vm.MuayeneNotu);
        if (sonuc.HataTuru == HataTuru.Bulunamadi) return NotFound();
        if (!sonuc.Basarili) { ModelState.AddModelError("", sonuc.Hata!); return View(vm); }
        TempData["Mesaj"] = "Muayene notu kaydedildi, randevu tamamlandı.";
        return RedirectToAction(nameof(Details), new { id = vm.RandevuId });
    }

    private async Task<IActionResult> DurumDegistir(int id, RandevuDurumu durum, string mesaj)
    {
        var sonuc = await _service.DurumDegistirAsync(id, durum, User);
        if (sonuc.HataTuru == HataTuru.Bulunamadi) return NotFound();
        if (sonuc.HataTuru == HataTuru.Yetkisiz) return Forbid();
        if (sonuc.Basarili) TempData["Mesaj"] = mesaj; else TempData["Hata"] = sonuc.Hata;
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task ListeleriDoldur()
    {
        // Üye sadece kendi hayvanlarını görür (Admin: hepsini, sahibiyle birlikte)
        var hayvanQ = _db.EvcilHayvanlar.Include(h => h.Sahip).AsQueryable();
        if (!User.AdminMi()) { var uid = User.KullaniciId(); hayvanQ = hayvanQ.Where(h => h.SahipId == uid); }
        var hayvanlar = await hayvanQ.OrderBy(h => h.Ad).ToListAsync();
        ViewBag.Hayvanlar = new SelectList(hayvanlar.Select(h => new { h.Id, Ad = User.AdminMi() ? $"{h.Ad} ({h.Sahip?.AdSoyad})" : h.Ad }), "Id", "Ad");
        ViewBag.Hizmetler = new SelectList(await _db.Hizmetler.OrderBy(h => h.Ad)
            .Select(h => new { h.Id, Ad = h.Ad + " (" + h.SureDakika + " dk)" }).ToListAsync(), "Id", "Ad");
        ViewBag.Veterinerler = new SelectList(await _db.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync(), "Id", "AdSoyad");
    }
}
