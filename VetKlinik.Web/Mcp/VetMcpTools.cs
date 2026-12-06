using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Mcp;

// Yapay zekâ asistanının çağırabileceği araçlar.
// Hiçbir iş kuralı burada yazılmaz; hepsi MVC ve API ile ortak olan servis katmanından gelir.
// Kullanıcı kimliği, /mcp ucuna gönderilen Bearer anahtarından elde edilir.
[McpServerToolType]
public class VetMcpTools
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly RandevuService _randevular;
    private readonly AsiService _asilar;
    private readonly EvcilHayvanService _hayvanlar;
    private readonly VeterinerService _veterinerler;
    private readonly ClaimsPrincipal _user;

    public VetMcpTools(RandevuService randevular, AsiService asilar, EvcilHayvanService hayvanlar,
        VeterinerService veterinerler, IHttpContextAccessor http)
    {
        _randevular = randevular;
        _asilar = asilar;
        _hayvanlar = hayvanlar;
        _veterinerler = veterinerler;
        _user = http.HttpContext?.User ?? new ClaimsPrincipal();
    }

    [McpServerTool(Name = "hizmetleri_listele", ReadOnly = true)]
    [Description("Klinikte verilen hizmetleri id, süre (dakika) ve ücretleriyle listeler.")]
    public async Task<string> HizmetleriListele() =>
        JsonSerializer.Serialize(await _veterinerler.HizmetleriListeleAsync(), Json);

    [McpServerTool(Name = "hayvanlarim", ReadOnly = true)]
    [Description("Giriş yapan kullanıcının evcil hayvanlarını listeler.")]
    public async Task<string> Hayvanlarim()
    {
        var liste = await _hayvanlar.ErisilebilirHayvanlar(_user).OrderBy(h => h.Ad)
            .Select(h => new EvcilHayvanDto(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo)).ToListAsync();
        return JsonSerializer.Serialize(liste, Json);
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Verilen tarihte, seçilen hizmeti verebilecek hekimleri ve boş saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet id'si (hizmetleri_listele aracından alınabilir)")] int hizmetId,
        [Description("Tarih, yyyy-MM-dd biçiminde. Örn: 2026-12-01")] string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
            return "Hata: tarih yyyy-MM-dd biçiminde olmalıdır.";

        var sonuc = await _randevular.UygunSaatlerAsync(hizmetId, gun);
        if (!sonuc.Basarili) return "Hata: " + sonuc.Hata;
        if (sonuc.Veri!.Count == 0) return $"{gun:dd.MM.yyyy} tarihinde bu hizmet için boş saat bulunmuyor.";
        return JsonSerializer.Serialize(sonuc.Veri, Json);
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Evcil hayvanın geçmiş aşılarını ve yaklaşan (sonraki doz) aşılarını döner. Örn: 'Pamuk'un bir sonraki aşısı ne zaman?'")]
    public async Task<string> AsiTakvimi([Description("Evcil hayvanın adı. Örn: Pamuk")] string hayvanAdi)
    {
        var sonuc = await _asilar.AsiTakvimiAdaGoreAsync(hayvanAdi, _user);
        return sonuc.Basarili ? JsonSerializer.Serialize(sonuc.Veri, Json) : "Hata: " + sonuc.Hata;
    }

    [McpServerTool(Name = "randevu_olustur", Destructive = false)]
    [Description("'Bekliyor' durumunda yeni bir randevu oluşturur. Saat uygun değilse (hekim müsait değil, çakışma var vb.) nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanın adı")] string hayvanAdi,
        [Description("Hizmet id'si")] int hizmetId,
        [Description("Veteriner id'si (uygun_saatler aracından alınabilir)")] int veterinerId,
        [Description("Randevu başlangıcı, yyyy-MM-dd HH:mm biçiminde. Örn: 2026-12-01 10:30")] string tarihSaat,
        [Description("İsteğe bağlı not")] string? not = null)
    {
        if (!DateTime.TryParseExact(tarihSaat, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangic))
            return "Hata: tarihSaat 'yyyy-MM-dd HH:mm' biçiminde olmalıdır.";

        var hayvan = await _hayvanlar.AdaGoreBulAsync(hayvanAdi, _user);
        if (!hayvan.Basarili) return "Hata: " + hayvan.Hata;

        var sonuc = await _randevular.OlusturAsync(new RandevuOlusturDto
        {
            EvcilHayvanId = hayvan.Veri!.Id, HizmetId = hizmetId, VeterinerId = veterinerId,
            Baslangic = baslangic, SahipNotu = not
        }, _user);

        return sonuc.Basarili
            ? "Randevu oluşturuldu (onay bekliyor):\n" + JsonSerializer.Serialize(sonuc.Veri, Json)
            : "Randevu oluşturulamadı: " + sonuc.Hata;
    }

    [McpServerTool(Name = "randevularim", ReadOnly = true)]
    [Description("Kullanıcının randevularını (tarih, hizmet, hekim, durum) listeler.")]
    public async Task<string> Randevularim()
    {
        var liste = await _randevular.ErisilebilirRandevular(_user).OrderByDescending(r => r.Baslangic).Take(20).ToListAsync();
        return JsonSerializer.Serialize(liste.Select(RandevuService.DtoYap), Json);
    }
}
