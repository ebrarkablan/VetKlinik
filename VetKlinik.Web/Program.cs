using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Mcp;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

// Sayılarda ondalık ayıracı nokta olsun (form ve jQuery Validation uyumu için), tarih/gün adları Türkçe
var kultur = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.GetCultureInfo("tr-TR").Clone();
kultur.NumberFormat = System.Globalization.CultureInfo.InvariantCulture.NumberFormat;
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = kultur;
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = kultur;

var builder = WebApplication.CreateBuilder(args);

// ---- Veritabanı (SQLite, EF Core Code First) ----
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Varsayilan") ?? "Data Source=vetklinik.db",
        s => s.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

// ---- Identity ----
// Ödevde admin şifresi "sau" istendiği için şifre kuralları gevşetildi.
builder.Services.AddIdentity<AppUser, IdentityRole>(o =>
    {
        o.Password.RequiredLength = 3;
        o.Password.RequireDigit = false;
        o.Password.RequireLowercase = false;
        o.Password.RequireUppercase = false;
        o.Password.RequireNonAlphanumeric = false;
        o.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Hesap/Giris";
    o.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    // API ve MCP isteklerinde login sayfasına yönlendirme yerine 401/403 dön
    o.Events.OnRedirectToLogin = ctx =>
    {
        if (ApiIstegiMi(ctx.Request)) { ctx.Response.StatusCode = 401; return Task.CompletedTask; }
        ctx.Response.Redirect(ctx.RedirectUri); return Task.CompletedTask;
    };
    o.Events.OnRedirectToAccessDenied = ctx =>
    {
        if (ApiIstegiMi(ctx.Request)) { ctx.Response.StatusCode = 403; return Task.CompletedTask; }
        ctx.Response.Redirect(ctx.RedirectUri); return Task.CompletedTask;
    };
});

// Bearer anahtarı ile kimlik doğrulama (MCP istemcisi ve API için)
builder.Services.AddAuthentication()
    .AddScheme<Microsoft.AspNetCore.Authentication.AuthenticationSchemeOptions, ApiTokenAuthHandler>(ApiTokenAuthHandler.SemaAdi, null);

builder.Services.AddAuthorization(o =>
{
    // API: tarayıcı çerezi VEYA Bearer anahtarı kabul edilir
    o.AddPolicy("ApiKullanici", p => p
        .AddAuthenticationSchemes(IdentityConstants.ApplicationScheme, ApiTokenAuthHandler.SemaAdi)
        .RequireAuthenticatedUser());
    // MCP ucu: sadece Bearer anahtarı
    o.AddPolicy("McpKullanici", p => p
        .AddAuthenticationSchemes(ApiTokenAuthHandler.SemaAdi)
        .RequireAuthenticatedUser());
});

// ---- Servis katmanı (MVC + API + MCP ortak kullanır) ----
builder.Services.AddScoped<EvcilHayvanService>();
builder.Services.AddScoped<RandevuService>();
builder.Services.AddScoped<AsiService>();
builder.Services.AddScoped<RaporService>();
builder.Services.AddScoped<VeterinerService>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddHttpContextAccessor();

builder.Services.AddControllersWithViews();

// Türkçe karakterler HTML içinde &#x131; gibi kodlanmasın
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(o =>
    o.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));

// ---- MCP sunucusu ----
builder.Services.AddMcpServer()
    .WithHttpTransport(o => o.Stateless = true)
    .WithTools<VetMcpTools>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
    await SeedData.CalistirAsync(scope.ServiceProvider, app.Configuration);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// 404 vb. durumlarda boş sayfa yerine bilgilendirme sayfası (API istekleri hariç)
app.UseWhen(ctx => !ctx.Request.Path.StartsWithSegments("/api") && !ctx.Request.Path.StartsWithSegments("/mcp"),
    a => a.UseStatusCodePagesWithReExecute("/Home/Durum/{0}"));

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

// MCP ucu: /mcp  (yetkilendirme zorunlu)
app.MapMcp("/mcp").RequireAuthorization("McpKullanici");

app.Run();

static bool ApiIstegiMi(HttpRequest r) =>
    r.Path.StartsWithSegments("/api") || r.Path.StartsWithSegments("/mcp");

public partial class Program { }
