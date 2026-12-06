using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Web.Models;
using VetKlinik.Web.Services;

namespace VetKlinik.Web.Data;

// Uygulama ilk açıldığında rolleri, admin hesabını ve örnek verileri oluşturur.
public static class SeedData
{
    public static async Task CalistirAsync(IServiceProvider sp, IConfiguration config)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var rol in new[] { Roller.Admin, Roller.Veteriner, Roller.Uye })
            if (!await roleManager.RoleExistsAsync(rol)) await roleManager.CreateAsync(new IdentityRole(rol));

        var userManager = sp.GetRequiredService<UserManager<AppUser>>();
        var adminEmail = config["Seed:AdminEmail"] ?? "b231200037@sakarya.edu.tr";
        var adminSifre = config["Seed:AdminSifre"] ?? "sau";
        await KullaniciOlusturAsync(userManager, adminEmail, adminSifre, "Sistem Yöneticisi", Roller.Admin);

        if (await db.Hizmetler.AnyAsync()) return; // örnek veriler zaten eklenmiş

        db.Klinikler.Add(new Klinik
        {
            Ad = "Sakarya Pati Veteriner Kliniği", Adres = "Serdivan / Sakarya", Telefon = "0264 000 00 00",
            AcilisSaati = new(9, 0), KapanisSaati = new(18, 0)
        });

        var muayene = new Hizmet { Ad = "Genel Muayene", Aciklama = "Genel sağlık kontrolü", SureDakika = 30, Ucret = 750 };
        var asi = new Hizmet { Ad = "Aşı Uygulaması", Aciklama = "Karma, kuduz, iç-dış parazit", SureDakika = 15, Ucret = 500 };
        var kisir = new Hizmet { Ad = "Kısırlaştırma", Aciklama = "Genel anestezi altında operasyon", SureDakika = 120, Ucret = 6000 };
        var dis = new Hizmet { Ad = "Diş Temizliği", Aciklama = "Diş taşı temizliği", SureDakika = 60, Ucret = 2500 };
        var tiras = new Hizmet { Ad = "Tıraş ve Bakım", Aciklama = "Banyo, tüy kesimi, tırnak", SureDakika = 45, Ucret = 900 };
        var deri = new Hizmet { Ad = "Dermatoloji Muayenesi", Aciklama = "Deri ve tüy hastalıkları", SureDakika = 30, Ucret = 1000 };
        db.Hizmetler.AddRange(muayene, asi, kisir, dis, tiras, deri);

        var kucuk = new UzmanlikAlani { Ad = "Küçük Hayvan" };
        var egzotik = new UzmanlikAlani { Ad = "Egzotik Hayvan" };
        var cerrahi = new UzmanlikAlani { Ad = "Cerrahi" };
        var derm = new UzmanlikAlani { Ad = "Dermatoloji" };
        db.UzmanlikAlanlari.AddRange(kucuk, egzotik, cerrahi, derm, new UzmanlikAlani { Ad = "Diş Hekimliği" });

        var vetUser1 = await KullaniciOlusturAsync(userManager, "elif.vet@klinik.com", "sau", "Elif Yıldız", Roller.Veteriner);
        var vetUser2 = await KullaniciOlusturAsync(userManager, "mert.vet@klinik.com", "sau", "Mert Aydın", Roller.Veteriner);

        var hafta = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
        var elif = new Veteriner
        {
            AdSoyad = "Elif Yıldız", Unvan = "Vet. Hek.", Telefon = "05550000001", UserId = vetUser1.Id,
            Uzmanliklar = { kucuk, derm }, Hizmetler = { muayene, asi, deri, tiras },
            Musaitlikler = hafta.Select(g => new Musaitlik { Gun = g, Baslangic = new(9, 0), Bitis = new(13, 0) })
                .Concat(hafta.Select(g => new Musaitlik { Gun = g, Baslangic = new(14, 0), Bitis = new(17, 0) })).ToList()
        };
        var mert = new Veteriner
        {
            AdSoyad = "Mert Aydın", Unvan = "Op. Dr.", Telefon = "05550000002", UserId = vetUser2.Id,
            Uzmanliklar = { cerrahi, egzotik }, Hizmetler = { muayene, asi, kisir, dis },
            Musaitlikler = hafta.Select(g => new Musaitlik { Gun = g, Baslangic = new(10, 0), Bitis = new(18, 0) })
                .Append(new Musaitlik { Gun = DayOfWeek.Saturday, Baslangic = new(10, 0), Bitis = new(14, 0) }).ToList()
        };
        db.Veterinerler.AddRange(elif, mert);

        var uye = await KullaniciOlusturAsync(userManager, "ayse@ornek.com", "sau", "Ayşe Demir", Roller.Uye);
        var uye2 = await KullaniciOlusturAsync(userManager, "can@ornek.com", "sau", "Can Kaya", Roller.Uye);
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        var pamuk = new EvcilHayvan
        {
            Ad = "Pamuk", Tur = "Kedi", Irk = "Van Kedisi", DogumTarihi = bugun.AddYears(-2).AddMonths(-3), Kilo = 4.2, SahipId = uye.Id,
            AsiKayitlari =
            {
                new AsiKaydi { AsiAdi = "Karma Aşı", YapildigiTarih = bugun.AddMonths(-11), SonrakiDozTarihi = bugun.AddDays(20) },
                new AsiKaydi { AsiAdi = "Kuduz", YapildigiTarih = bugun.AddMonths(-10), SonrakiDozTarihi = bugun.AddMonths(2) },
                new AsiKaydi { AsiAdi = "İç Parazit", YapildigiTarih = bugun.AddMonths(-4), SonrakiDozTarihi = bugun.AddDays(-5) }
            }
        };
        var karabas = new EvcilHayvan
        {
            Ad = "Karabaş", Tur = "Köpek", Irk = "Golden Retriever", DogumTarihi = bugun.AddYears(-4), Kilo = 28, SahipId = uye.Id,
            AsiKayitlari = { new AsiKaydi { AsiAdi = "Kuduz", YapildigiTarih = bugun.AddMonths(-6), SonrakiDozTarihi = bugun.AddMonths(6) } }
        };
        var boncuk = new EvcilHayvan { Ad = "Boncuk", Tur = "Muhabbet Kuşu", Irk = "Budgie", DogumTarihi = bugun.AddYears(-1), Kilo = 0.04, SahipId = uye2.Id };
        db.EvcilHayvanlar.AddRange(pamuk, karabas, boncuk);
        await db.SaveChangesAsync();

        // Rapor ekranı boş görünmesin diye geçmiş birkaç randevu
        DateTime Gecmis(int gun, int saat) => DateTime.Today.AddDays(-gun).AddHours(saat);
        db.Randevular.AddRange(
            new Randevu { EvcilHayvanId = pamuk.Id, HizmetId = muayene.Id, VeterinerId = elif.Id, Baslangic = Gecmis(30, 10), SureDakika = 30, Ucret = 750, Durum = RandevuDurumu.Tamamlandi, MuayeneNotu = "Genel durumu iyi. Kilo ideal." },
            new Randevu { EvcilHayvanId = pamuk.Id, HizmetId = asi.Id, VeterinerId = elif.Id, Baslangic = Gecmis(20, 11), SureDakika = 15, Ucret = 500, Durum = RandevuDurumu.Tamamlandi, MuayeneNotu = "İç parazit uygulandı." },
            new Randevu { EvcilHayvanId = karabas.Id, HizmetId = dis.Id, VeterinerId = mert.Id, Baslangic = Gecmis(15, 14), SureDakika = 60, Ucret = 2500, Durum = RandevuDurumu.Tamamlandi, MuayeneNotu = "Diş taşı temizlendi." },
            new Randevu { EvcilHayvanId = boncuk.Id, HizmetId = muayene.Id, VeterinerId = mert.Id, Baslangic = Gecmis(5, 12), SureDakika = 30, Ucret = 750, Durum = RandevuDurumu.Reddedildi }
        );
        await db.SaveChangesAsync();
    }

    private static async Task<AppUser> KullaniciOlusturAsync(UserManager<AppUser> um, string email, string sifre, string adSoyad, string rol)
    {
        var user = await um.FindByEmailAsync(email);
        if (user is null)
        {
            user = new AppUser { UserName = email, Email = email, EmailConfirmed = true, AdSoyad = adSoyad };
            var sonuc = await um.CreateAsync(user, sifre);
            if (!sonuc.Succeeded) throw new Exception(string.Join("; ", sonuc.Errors.Select(e => e.Description)));
        }
        if (!await um.IsInRoleAsync(user, rol)) await um.AddToRoleAsync(user, rol);
        return user;
    }
}
