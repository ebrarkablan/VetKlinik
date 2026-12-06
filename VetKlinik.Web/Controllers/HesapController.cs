using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;
using VetKlinik.Web.ViewModels;

namespace VetKlinik.Web.Controllers;

public class HesapController : Controller
{
    private readonly UserManager<AppUser> _userManager;
    private readonly SignInManager<AppUser> _signInManager;
    private readonly TokenService _tokenService;

    public HesapController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager, TokenService tokenService)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _tokenService = tokenService;
    }

    [HttpGet]
    public IActionResult Giris(string? returnUrl = null) => View(new GirisVM { ReturnUrl = returnUrl });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisVM vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var sonuc = await _signInManager.PasswordSignInAsync(vm.Email, vm.Sifre, vm.BeniHatirla, lockoutOnFailure: false);
        if (!sonuc.Succeeded)
        {
            ModelState.AddModelError("", "E-posta veya şifre hatalı.");
            return View(vm);
        }
        if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl)) return Redirect(vm.ReturnUrl);

        var user = await _userManager.FindByEmailAsync(vm.Email);
        if (await _userManager.IsInRoleAsync(user!, Roller.Admin)) return RedirectToAction("Index", "Admin");
        return RedirectToAction("Index", "Randevular");
    }

    [HttpGet]
    public IActionResult Kayit() => View(new KayitVM());

    // Kayıt olan herkes "Uye" (hayvan sahibi) rolünü alır
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitVM vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = new AppUser { UserName = vm.Email, Email = vm.Email, AdSoyad = vm.AdSoyad, PhoneNumber = vm.Telefon };
        var sonuc = await _userManager.CreateAsync(user, vm.Sifre);
        if (!sonuc.Succeeded)
        {
            foreach (var e in sonuc.Errors)
                ModelState.AddModelError("", e.Code == "DuplicateUserName" || e.Code == "DuplicateEmail" ? "Bu e-posta ile kayıtlı bir kullanıcı var." : e.Description);
            return View(vm);
        }
        await _userManager.AddToRoleAsync(user, Roller.Uye);
        await _signInManager.SignInAsync(user, isPersistent: false);
        TempData["Mesaj"] = "Hoş geldiniz! Şimdi evcil hayvanınızı ekleyebilirsiniz.";
        return RedirectToAction("Create", "EvcilHayvanlar");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await _signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult ErisimEngellendi() => View();

    [Authorize]
    public async Task<IActionResult> Profil()
    {
        var user = await _userManager.GetUserAsync(User);
        ViewBag.Roller = await _userManager.GetRolesAsync(user!);
        return View(user);
    }

    // MCP istemcisi için kişisel erişim anahtarı üretir (eskisi geçersiz olur)
    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> TokenUret()
    {
        var user = await _userManager.GetUserAsync(User);
        TempData["YeniToken"] = await _tokenService.YeniTokenUretAsync(user!);
        return RedirectToAction(nameof(Profil));
    }
}
