using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Data;
using VetKlinik.Web.Dtos;
using VetKlinik.Web.Models;

namespace VetKlinik.Web.Services;

// Randevu ile ilgili TÜM iş kuralları burada.
// RandevularController (MVC), RandevularApiController (REST) ve VetMcpTools (MCP) bu sınıfı çağırır.
public class RandevuService
{
    public const int SlotAraligiDakika = 15;

    // Çakışma hesabında dikkate alınan durumlar (reddedilen/iptal edilen randevu saati boşaltır)
    private static readonly RandevuDurumu[] AktifDurumlar =
        { RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi };

    private readonly AppDbContext _db;
    private readonly EvcilHayvanService _hayvanlar;

    public RandevuService(AppDbContext db, EvcilHayvanService hayvanlar)
    {
        _db = db;
        _hayvanlar = hayvanlar;
    }

    // ---------- Sorgular ----------

    // Rol bazlı filtre: Admin hepsini, Veteriner kendine alınanları, Üye kendi hayvanlarınınkini görür
    public IQueryable<Randevu> ErisilebilirRandevular(ClaimsPrincipal user)
    {
        var q = _db.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .AsQueryable();

        if (user.AdminMi()) return q;
        var uid = user.KullaniciId();
        if (user.VeterinerMi()) return q.Where(r => r.Veteriner!.UserId == uid);
        return q.Where(r => r.EvcilHayvan!.SahipId == uid);
    }

    public Task<Randevu?> BulAsync(int id, ClaimsPrincipal user) =>
        ErisilebilirRandevular(user).FirstOrDefaultAsync(r => r.Id == id);

    public static RandevuDto DtoYap(Randevu r) => new(
        r.Id, r.EvcilHayvanId, r.EvcilHayvan?.Ad ?? "", r.Hizmet?.Ad ?? "", r.Veteriner?.AdSoyad ?? "",
        r.Baslangic, r.Bitis, r.SureDakika, r.Ucret, DurumMetni(r.Durum), r.MuayeneNotu);

    public static string DurumMetni(RandevuDurumu d) => d switch
    {
        RandevuDurumu.Bekliyor => "Bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        RandevuDurumu.IptalEdildi => "İptal Edildi",
        _ => d.ToString()
    };

    // ---------- Uygun saatler ----------

    // Belirli bir tarihte, seçilen hizmeti veren hekimlerin boş saatlerini hesaplar.
    public async Task<IslemSonucu<List<UygunHekimDto>>> UygunSaatlerAsync(int hizmetId, DateOnly tarih, int? veterinerId = null)
    {
        var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
        if (hizmet is null) return IslemSonucu<List<UygunHekimDto>>.Bulunamadi("Hizmet bulunamadı.");

        var klinik = await _db.Klinikler.OrderBy(k => k.Id).FirstAsync();
        var sonuc = new List<UygunHekimDto>();
        if (tarih < DateOnly.FromDateTime(DateTime.Today) || (tarih.DayOfWeek == DayOfWeek.Sunday && !klinik.PazarAcik))
            return IslemSonucu<List<UygunHekimDto>>.Tamam(sonuc);

        var hekimler = await _db.Veterinerler
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .Where(v => veterinerId == null || v.Id == veterinerId)
            .Include(v => v.Musaitlikler)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);
        var hekimIdleri = hekimler.Select(h => h.Id).ToList();
        var oGununRandevulari = await _db.Randevular
            .Where(r => hekimIdleri.Contains(r.VeterinerId) && AktifDurumlar.Contains(r.Durum)
                        && r.Baslangic >= gunBasi && r.Baslangic < gunSonu)
            .ToListAsync();

        foreach (var hekim in hekimler)
        {
            var bosSaatler = new List<string>();
            foreach (var aralik in hekim.Musaitlikler.Where(m => m.Gun == tarih.DayOfWeek).OrderBy(m => m.Baslangic))
            {
                // Hekimin çalışma aralığını klinik saatleriyle kesiştir
                var bas = aralik.Baslangic > klinik.AcilisSaati ? aralik.Baslangic : klinik.AcilisSaati;
                var bit = aralik.Bitis < klinik.KapanisSaati ? aralik.Bitis : klinik.KapanisSaati;

                for (var t = tarih.ToDateTime(bas); t.AddMinutes(hizmet.SureDakika) <= tarih.ToDateTime(bit); t = t.AddMinutes(SlotAraligiDakika))
                {
                    if (t <= DateTime.Now) continue;
                    var tBitis = t.AddMinutes(hizmet.SureDakika);
                    bool dolu = oGununRandevulari.Any(r => r.VeterinerId == hekim.Id && Cakisiyor(r.Baslangic, r.Bitis, t, tBitis));
                    if (!dolu) bosSaatler.Add(t.ToString("HH:mm"));
                }
            }
            if (bosSaatler.Count > 0) sonuc.Add(new UygunHekimDto(hekim.Id, hekim.AdSoyad, bosSaatler));
        }
        return IslemSonucu<List<UygunHekimDto>>.Tamam(sonuc);
    }

    // İki zaman aralığı çakışıyor mu? [a1,a2) ile [b1,b2)
    public static bool Cakisiyor(DateTime a1, DateTime a2, DateTime b1, DateTime b2) => a1 < b2 && b1 < a2;

    // ---------- Oluşturma / Güncelleme ----------

    public async Task<IslemSonucu<RandevuDto>> OlusturAsync(RandevuOlusturDto dto, ClaimsPrincipal user)
    {
        // Üye sadece kendi hayvanına randevu alabilir (Admin herkese)
        var hayvan = await _hayvanlar.SahipOlarakBulAsync(dto.EvcilHayvanId, user);
        if (hayvan is null) return IslemSonucu<RandevuDto>.Bulunamadi("Evcil hayvan bulunamadı.");

        var hizmet = await _db.Hizmetler.FindAsync(dto.HizmetId);
        if (hizmet is null) return IslemSonucu<RandevuDto>.Bulunamadi("Hizmet bulunamadı.");

        var hata = await UygunlukHatasiAsync(dto.VeterinerId, hizmet, dto.EvcilHayvanId, dto.Baslangic, haricRandevuId: null);
        if (hata is not null) return hata.HataTuru == HataTuru.Bulunamadi
            ? IslemSonucu<RandevuDto>.Bulunamadi(hata.Hata!) : IslemSonucu<RandevuDto>.Gecersiz(hata.Hata!);

        var randevu = new Randevu
        {
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmet.Id,
            VeterinerId = dto.VeterinerId,
            Baslangic = dto.Baslangic,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            SahipNotu = dto.SahipNotu,
            Durum = RandevuDurumu.Bekliyor
        };
        _db.Randevular.Add(randevu);
        await _db.SaveChangesAsync();

        var kayit = await ErisilebilirRandevular(user).FirstAsync(r => r.Id == randevu.Id);
        return IslemSonucu<RandevuDto>.Tamam(DtoYap(kayit));
    }

    // Admin randevunun tarih/hekim/hizmet bilgisini değiştirebilir; yine aynı kurallar uygulanır
    public async Task<IslemSonucu<RandevuDto>> GuncelleAsync(int id, RandevuOlusturDto dto, ClaimsPrincipal user)
    {
        var randevu = await BulAsync(id, user);
        if (randevu is null) return IslemSonucu<RandevuDto>.Bulunamadi("Randevu bulunamadı.");
        if (!user.AdminMi() && randevu.Durum != RandevuDurumu.Bekliyor)
            return IslemSonucu<RandevuDto>.Gecersiz("Sadece 'Bekliyor' durumundaki randevular düzenlenebilir.");

        var hayvan = await _hayvanlar.SahipOlarakBulAsync(dto.EvcilHayvanId, user);
        if (hayvan is null) return IslemSonucu<RandevuDto>.Bulunamadi("Evcil hayvan bulunamadı.");
        var hizmet = await _db.Hizmetler.FindAsync(dto.HizmetId);
        if (hizmet is null) return IslemSonucu<RandevuDto>.Bulunamadi("Hizmet bulunamadı.");

        var hata = await UygunlukHatasiAsync(dto.VeterinerId, hizmet, dto.EvcilHayvanId, dto.Baslangic, haricRandevuId: id);
        if (hata is not null) return IslemSonucu<RandevuDto>.Gecersiz(hata.Hata!);

        randevu.EvcilHayvanId = hayvan.Id;
        randevu.HizmetId = hizmet.Id;
        randevu.VeterinerId = dto.VeterinerId;
        randevu.Baslangic = dto.Baslangic;
        randevu.SureDakika = hizmet.SureDakika;
        randevu.Ucret = hizmet.Ucret;
        randevu.SahipNotu = dto.SahipNotu;
        if (!user.AdminMi()) randevu.Durum = RandevuDurumu.Bekliyor;
        await _db.SaveChangesAsync();

        var kayit = await ErisilebilirRandevular(user).FirstAsync(r => r.Id == id);
        return IslemSonucu<RandevuDto>.Tamam(DtoYap(kayit));
    }

    // Randevu alınabilir mi? Alınamıyorsa nedenini döndürür, alınabiliyorsa null.
    private async Task<IslemSonucu<bool>?> UygunlukHatasiAsync(int veterinerId, Hizmet hizmet, int hayvanId, DateTime baslangic, int? haricRandevuId)
    {
        var hekim = await _db.Veterinerler
            .Include(v => v.Hizmetler).Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (hekim is null) return IslemSonucu<bool>.Bulunamadi("Veteriner bulunamadı.");

        if (!hekim.Hizmetler.Any(h => h.Id == hizmet.Id))
            return IslemSonucu<bool>.Gecersiz($"{hekim.AdSoyad} '{hizmet.Ad}' hizmetini vermiyor.");

        if (baslangic <= DateTime.Now)
            return IslemSonucu<bool>.Gecersiz("Geçmiş bir tarihe randevu alınamaz.");

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        if (bitis.Date != baslangic.Date)
            return IslemSonucu<bool>.Gecersiz("Randevu gün içinde bitmelidir.");

        var klinik = await _db.Klinikler.OrderBy(k => k.Id).FirstAsync();
        var basSaat = TimeOnly.FromDateTime(baslangic);
        var bitSaat = TimeOnly.FromDateTime(bitis);

        if (baslangic.DayOfWeek == DayOfWeek.Sunday && !klinik.PazarAcik)
            return IslemSonucu<bool>.Gecersiz("Klinik pazar günü kapalıdır.");
        if (basSaat < klinik.AcilisSaati || bitSaat > klinik.KapanisSaati)
            return IslemSonucu<bool>.Gecersiz($"Klinik {klinik.AcilisSaati:HH\\:mm}-{klinik.KapanisSaati:HH\\:mm} saatleri arasında hizmet vermektedir.");

        var gunAraliklari = hekim.Musaitlikler.Where(m => m.Gun == baslangic.DayOfWeek).OrderBy(m => m.Baslangic).ToList();
        if (!gunAraliklari.Any(m => m.Baslangic <= basSaat && bitSaat <= m.Bitis))
        {
            var calisma = gunAraliklari.Count == 0 ? "bu gün çalışmıyor"
                : "bu gün şu saatlerde çalışıyor: " + string.Join(", ", gunAraliklari.Select(m => $"{m.Baslangic:HH\\:mm}-{m.Bitis:HH\\:mm}"));
            return IslemSonucu<bool>.Gecersiz($"{hekim.AdSoyad} seçilen saatte müsait değil ({hizmet.SureDakika} dk hizmet süresi dahil). Hekim {calisma}.");
        }

        // Aynı gündeki aktif randevuları çekip süreleriyle birlikte çakışma kontrolü yap
        var gunBasi = baslangic.Date;
        var gunSonu = gunBasi.AddDays(1);
        var mevcutlar = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .Where(r => (r.VeterinerId == veterinerId || r.EvcilHayvanId == hayvanId)
                        && AktifDurumlar.Contains(r.Durum)
                        && r.Baslangic >= gunBasi && r.Baslangic < gunSonu
                        && (haricRandevuId == null || r.Id != haricRandevuId))
            .ToListAsync();

        var hekimCakisma = mevcutlar.FirstOrDefault(r => r.VeterinerId == veterinerId && Cakisiyor(r.Baslangic, r.Bitis, baslangic, bitis));
        if (hekimCakisma is not null)
            return IslemSonucu<bool>.Gecersiz($"{hekim.AdSoyad} için {hekimCakisma.Baslangic:HH:mm}-{hekimCakisma.Bitis:HH:mm} arasında başka bir randevu var. Lütfen başka bir saat seçin.");

        var hayvanCakisma = mevcutlar.FirstOrDefault(r => r.EvcilHayvanId == hayvanId && Cakisiyor(r.Baslangic, r.Bitis, baslangic, bitis));
        if (hayvanCakisma is not null)
            return IslemSonucu<bool>.Gecersiz($"{hayvanCakisma.EvcilHayvan?.Ad} için {hayvanCakisma.Baslangic:HH:mm}-{hayvanCakisma.Bitis:HH:mm} arasında zaten bir randevu var.");

        return null;
    }

    // ---------- Onay / Red / Tamamlama / İptal ----------

    public async Task<IslemSonucu<RandevuDto>> DurumDegistirAsync(int id, RandevuDurumu yeniDurum, ClaimsPrincipal user, string? muayeneNotu = null)
    {
        var randevu = await BulAsync(id, user);
        if (randevu is null) return IslemSonucu<RandevuDto>.Bulunamadi("Randevu bulunamadı.");

        bool yonetici = user.AdminMi() || user.VeterinerMi(); // veteriner zaten sadece kendi randevusunu bulabilir
        switch (yeniDurum)
        {
            case RandevuDurumu.Onaylandi:
            case RandevuDurumu.Reddedildi:
                if (!yonetici) return IslemSonucu<RandevuDto>.Yetkisiz("Bu işlem için yetkiniz yok.");
                if (randevu.Durum != RandevuDurumu.Bekliyor)
                    return IslemSonucu<RandevuDto>.Gecersiz("Sadece 'Bekliyor' durumundaki randevular onaylanabilir/reddedilebilir.");
                break;
            case RandevuDurumu.Tamamlandi:
                if (!yonetici) return IslemSonucu<RandevuDto>.Yetkisiz("Bu işlem için yetkiniz yok.");
                if (randevu.Durum != RandevuDurumu.Onaylandi && randevu.Durum != RandevuDurumu.Tamamlandi)
                    return IslemSonucu<RandevuDto>.Gecersiz("Sadece onaylanmış randevular tamamlanabilir.");
                if (string.IsNullOrWhiteSpace(muayeneNotu))
                    return IslemSonucu<RandevuDto>.Gecersiz("Muayene notu zorunludur.");
                randevu.MuayeneNotu = muayeneNotu.Trim();
                break;
            case RandevuDurumu.IptalEdildi:
                if (randevu.Durum is not (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
                    return IslemSonucu<RandevuDto>.Gecersiz("Bu randevu iptal edilemez.");
                break;
            default:
                return IslemSonucu<RandevuDto>.Gecersiz("Geçersiz durum.");
        }

        randevu.Durum = yeniDurum;
        await _db.SaveChangesAsync();
        return IslemSonucu<RandevuDto>.Tamam(DtoYap(randevu));
    }
}
