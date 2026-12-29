# Pati Veteriner – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Proje Başlığı** | Veteriner Kliniği Randevu ve Hasta Takip Sistemi (MCP destekli) |
| **Öğrenci No** | B231200037 |
| **Adı Soyadı** | Ayşe Ebrar Kablan |
| **Ders Grubu** | 1. Öğretim A Grubu |
| **GitHub** | https://github.com/ebrarkablan/VetKlinik |

---

## 1. Proje Tanıtımı

ASP.NET Core MVC (.NET 10) ile geliştirilmiş bu uygulama; bir veteriner kliniğinin hizmetlerini, hekimlerini, hekimlerin müsaitlik saatlerini, evcil hayvanların aşı ve muayene geçmişini ve hayvan sahiplerinin randevularını yönetir.

Uygulama ayrıca bir **MCP (Model Context Protocol) sunucusu** içerir. Hayvan sahibi, Claude Desktop / VS Code gibi bir yapay zekâ asistanına *"Pamuk'un bir sonraki aşısı ne zaman?"* diye sorduğunda asistan cevabı doğrudan bu uygulamadan alır.

### Özellikler

- **Klinik tanımı:** Klinik bilgisi, açılış/kapanış saatleri, pazar günü açık/kapalı (tek klinik).
- **Hizmetler:** Muayene, aşı, kısırlaştırma, diş temizliği, tıraş-bakım vb.; süre ve ücretleriyle (tam CRUD).
- **Veteriner hekimler:** Uzmanlık alanları (çoka-çok), verebildiği hizmetler (çoka-çok), haftalık müsaitlik aralıkları, her hekime ait giriş hesabı (tam CRUD).
- **Hayvan sahibi ve evcil hayvan:** Üye olma; birden fazla hayvan (tür, ırk, doğum tarihi, kilo, isteğe bağlı fotoğraf).
- **Aşı kayıtları:** Aşı adı, yapıldığı tarih, sonraki doz tarihi; "Yaklaşıyor / Gecikti" uyarıları.
- **Randevu sistemi:**
  - Hayvan + hizmet + hekim + tarih/saat seçimi; boş saatler jQuery ile REST API'den canlı çekilir.
  - Hekim müsaitliği, klinik saatleri ve **hizmet süresi dahil** çakışma kontrolü; uygun değilse nedeni açıklanır.
  - Süre ve ücret randevu anında kopyalanır (fiyat sonradan değişse de eski kayıt bozulmaz).
  - Onay mekanizması: randevu **Bekliyor** olarak oluşur, Admin veya ilgili veteriner **onaylar / reddeder**.
  - Hekim, tamamlanan randevu için **muayene notu** girer.
- **Admin paneli:** Özet sayılar, bekleyen randevular (tek tıkla onay/red), hizmet bazlı randevu ve ciro raporu.
- **Rol bazlı yetkilendirme:** Admin, Veteriner, Üye.
- **Doğrulama:** DataAnnotations + `IValidatableObject` (sunucu) ve jQuery Unobtrusive Validation (istemci).

### Kullanılan Teknolojiler

ASP.NET Core MVC (.NET 10 LTS) · C# · SQLite · Entity Framework Core 10 (Code First, Migration) · LINQ · ASP.NET Core Identity · ModelContextProtocol.AspNetCore (MCP C# SDK) · Bootstrap 5 · HTML5, CSS3, JavaScript, jQuery

---

## 2. Kurulum ve Çalıştırma

```bash
git clone https://github.com/ebrarkablan/VetKlinik.git
cd VetKlinik/VetKlinik.Web
dotnet run
```

Uygulama `http://localhost:5080` adresinde açılır. İlk çalıştırmada migration otomatik uygulanır ve örnek veriler eklenir (SQLite dosyası: `vetklinik.db`, depoya eklenmez).

### Hazır Hesaplar

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | `b231200037@sakarya.edu.tr` | `sau` |
| Veteriner | `elif.vet@klinik.com` | `sau` |
| Veteriner | `mert.vet@klinik.com` | `sau` |
| Üye | `ayse@ornek.com` (Pamuk, Karabaş) | `sau` |
| Üye | `can@ornek.com` (Boncuk) | `sau` |

> Admin e-postası `appsettings.json` içindeki `Seed:AdminEmail` alanından gelir. Bağlantı dizesinde parola yoktur; gerçek bir sunucu kullanılacaksa parola `dotnet user-secrets` ile verilmelidir, depoya konmaz.

### Sorun Giderme

| Sorun | Çözüm |
|---|---|
| Örnek verilere baştan dönmek istiyorum | Uygulamayı kapatın, `VetKlinik.Web` içindeki `vetklinik.db*` dosyalarını silin ve `dotnet run` ile yeniden başlatın. Eklediğiniz kayıtlar silinir. |
| 5080 portu kullanımda | `dotnet run --urls http://localhost:5090` ile başka bir port verin. MCP adresindeki portu da aynı şekilde değiştirin. |
| MCP veya API isteği 401 dönüyor | **Profil** sayfasından yeni bir erişim anahtarı üretin. Yeni anahtar üretilince eskisi geçersiz olur. |

---

## 3. Mimari

```
VetKlinik.Web/
├── Models/          Entity sınıfları (Klinik, Hizmet, Veteriner, Musaitlik, EvcilHayvan, AsiKaydi, Randevu, AppUser)
├── Data/            AppDbContext (Fluent API ilişkileri) ve SeedData
├── Migrations/      EF Core Code First migration'ları
├── Services/        İŞ KURALLARI (tek yer): RandevuService, AsiService, EvcilHayvanService, RaporService, VeterinerService
│                    + ApiTokenAuthHandler (Bearer anahtar doğrulama)
├── Dtos/            API ve MCP'nin döndürdüğü DTO'lar
├── Controllers/     MVC controller'ları (sayfalar)
├── Api/             REST API controller'ları
├── Mcp/             VetMcpTools – MCP araçları
├── ViewModels/      Form modelleri
└── Views/           Razor görünümleri (Bootstrap 5)
```

**Tek servis katmanı:** Randevu çakışma kontrolü, uygun saat hesabı, "kim hangi hayvanı görebilir" kuralı gibi tüm iş kuralları `Services/` altında yazılıdır. MVC sayfaları, REST API ve MCP araçları aynı servisleri çağırır:

```
 MVC (RandevularController) ─┐
 REST (RandevularApiController) ─┼──► RandevuService ──► AppDbContext ──► SQLite
 MCP (VetMcpTools.randevu_olustur) ─┘
```

**Veri izolasyonu (IDOR koruması):** `EvcilHayvanService.ErisilebilirHayvanlar(user)` ve `RandevuService.ErisilebilirRandevular(user)` sorguları rolü dikkate alarak filtreler (Admin → hepsi, Veteriner → kendisine alınan randevular, Üye → kendi hayvanları). Bir üye adres çubuğunda `/EvcilHayvanlar/Details/1` gibi başka birinin id'sini yazarsa **404** alır.

---

## 4. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    AspNetUsers ||--o{ EvcilHayvan : "sahibidir"
    AspNetUsers |o--o| Veteriner : "giriş hesabı"
    Veteriner }o--o{ UzmanlikAlani : "VeterinerUzmanliklari"
    Veteriner }o--o{ Hizmet : "VeterinerHizmetleri"
    Veteriner ||--o{ Musaitlik : "çalışma aralıkları"
    Veteriner ||--o{ Randevu : "hekim"
    Hizmet ||--o{ Randevu : "hizmet"
    EvcilHayvan ||--o{ Randevu : "hasta"
    EvcilHayvan ||--o{ AsiKaydi : "aşılar"

    AspNetUsers { string Id PK
        string Email
        string AdSoyad
        string McpTokenHash }
    Klinik { int Id PK
        string Ad
        time AcilisSaati
        time KapanisSaati
        bool PazarAcik }
    Hizmet { int Id PK
        string Ad
        int SureDakika
        decimal Ucret }
    UzmanlikAlani { int Id PK
        string Ad }
    Veteriner { int Id PK
        string AdSoyad
        string Unvan
        string UserId FK }
    Musaitlik { int Id PK
        int VeterinerId FK
        int Gun
        time Baslangic
        time Bitis }
    EvcilHayvan { int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        double Kilo
        string FotoYolu
        string SahipId FK }
    AsiKaydi { int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi }
    Randevu { int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        datetime Baslangic
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu }
```

- **Çoka-çok:** Veteriner–Hizmet ve Veteriner–UzmanlikAlani (EF Core ara tabloları otomatik oluşturur).
- **Silme davranışları:** Randevusu olan hizmet/veteriner silinemez (`Restrict`); hayvan silinince aşı ve randevuları da silinir (`Cascade`).
- **Randevu.Durum:** `Bekliyor(0)`, `Onaylandi(1)`, `Reddedildi(2)`, `Tamamlandi(3)`, `IptalEdildi(4)`.
- Identity tabloları (AspNetRoles, AspNetUserRoles vb.) diyagramda sadeleştirilmiştir.

### Çakışma Kuralı

Yeni randevu `[başlangıç, başlangıç + hizmet süresi)` aralığını kaplar. Aşağıdakilerden biri varsa reddedilir ve nedeni gösterilir:

1. Hekim bu hizmeti vermiyor.
2. Geçmiş tarih / klinik kapalı / klinik saatleri dışında.
3. Aralık, hekimin o günkü müsaitlik aralıklarından birinin **içine tamamen** sığmıyor.
4. Aynı hekimin aktif (Bekliyor, Onaylandı, Tamamlandı) bir randevusuyla çakışıyor: `mevcut.Baslangic < yeniBitis && yeniBaslangic < mevcut.Bitis`.
5. Aynı hayvanın aynı saatte başka randevusu var.

---

## 5. Ekran Görüntüleri

| | |
|---|---|
| Ana sayfa ![](docs/screenshots/01-anasayfa.png) | Admin paneli ![](docs/screenshots/09-admin-paneli.png) |
| Randevu al – uygun saatler (API'den) ![](docs/screenshots/03-randevu-al-uygun-saatler.png) | Çakışma uyarısı ![](docs/screenshots/04-randevu-cakisma-uyarisi.png) |
| Veterinerin randevuları (onay/red) ![](docs/screenshots/13-veteriner-randevulari.png) | Muayene notu ![](docs/screenshots/14-muayene-notu.png) |
| Aşı takvimi ![](docs/screenshots/06-asi-takvimi.png) | Evcil hayvan detayı ![](docs/screenshots/07-evcil-hayvan-detay.png) |
| Ciro raporu ![](docs/screenshots/10-ciro-raporu.png) | Veteriner düzenleme (uzmanlık/hizmet) ![](docs/screenshots/11-veteriner-duzenle.png) |
| Müsaitlik saatleri ![](docs/screenshots/12-musaitlik.png) | İstemci tarafı doğrulama ![](docs/screenshots/02-kayit-validation.png) |
| Başka üyenin hayvanı → 404 ![](docs/screenshots/17-yetkisiz-erisim-404.png) | MCP erişim anahtarı ![](docs/screenshots/08-mcp-erisim-anahtari.png) |

---

## 6. REST API

Tüm uçlar DTO döndürür (entity değil). Kimlik doğrulama: tarayıcı çerezi **veya** `Authorization: Bearer <anahtar>` başlığı.

| Metot | Uç | Yetki | Açıklama | Durum Kodları |
|---|---|---|---|---|
| GET | `/api/hizmetler` | Herkes | Hizmet listesi | 200 |
| GET | `/api/veterinerler?uzmanlik=&hizmetId=` | Herkes | Hekimler (LINQ ile uzmanlık / hizmet filtresi) | 200 |
| GET | `/api/veterinerler/uygun?hizmetId=&tarih=` | Herkes | Belirli tarihte, seçilen hizmet için uygun hekimler ve boş saatleri | 200, 400, 404 |
| GET | `/api/hayvanlar` | Giriş | Kullanıcının erişebildiği hayvanlar | 200, 401 |
| GET | `/api/hayvanlar/{id}/asilar` | Giriş | Aşı geçmişi + yaklaşan aşılar | 200, 401, 404 |
| GET | `/api/randevular?durum=` | Giriş | Rol bazlı randevu listesi | 200, 401 |
| GET | `/api/randevular/{id}` | Giriş | Randevu detayı | 200, 401, 404 |
| POST | `/api/randevular` | Giriş | Randevu oluştur (Bekliyor) | 201, 400, 401, 404 |
| GET | `/api/raporlar/hizmet-ciro?baslangic=&bitis=` | Admin | Hizmet türüne göre randevu sayısı ve ciro | 200, 400, 401, 403 |

### Örnek İstek / Cevap

**Başarılı randevu (201 Created):**

```http
POST /api/randevular
Authorization: Bearer vk_xxxxxxxx
Content-Type: application/json

{ "evcilHayvanId": 2, "hizmetId": 1, "veterinerId": 2, "baslangic": "2026-12-03T11:00:00" }
```

```http
HTTP/1.1 201 Created
Location: http://localhost:5080/api/randevular/8

{"id":8,"evcilHayvanId":2,"hayvanAdi":"Karabaş","hizmetAdi":"Genel Muayene","veterinerAdi":"Mert Aydın",
 "baslangic":"2026-12-03T11:00:00","bitis":"2026-12-03T11:30:00","sureDakika":30,"ucret":750,
 "durum":"Bekliyor","muayeneNotu":null}
```

**Çakışan randevu (400 Bad Request):**

```http
POST /api/randevular
{ "evcilHayvanId": 1, "hizmetId": 1, "veterinerId": 2, "baslangic": "2026-12-03T11:15:00" }

HTTP/1.1 400 Bad Request
{"hata":"Mert Aydın için 11:00-11:30 arasında başka bir randevu var. Lütfen başka bir saat seçin."}
```

**Uygun hekimler (LINQ):** `GET /api/veterinerler/uygun?hizmetId=2&tarih=2026-11-30`

![](docs/screenshots/16-api-uygun-hekimler.png)

---

## 7. MCP Sunucusu

- **Uç:** `http://localhost:5080/mcp` (Streamable HTTP, stateless)
- **Paket:** `ModelContextProtocol.AspNetCore`
- **Yetkilendirme:** Kullanıcı **Profil** sayfasından kişisel erişim anahtarı üretir. Veritabanında anahtarın sadece SHA-256 özeti tutulur. İstemci `Authorization: Bearer <anahtar>` gönderir; anahtarsız veya hatalı istek **401** alır. Araçlar, anahtarın sahibi olan kullanıcının kimliğiyle servis katmanını çağırdığı için **yalnızca o kullanıcının verisi** döner.

| Araç | Tür | Açıklama |
|---|---|---|
| `hizmetleri_listele()` | Okuma | Hizmetler, süre ve ücretleri |
| `hayvanlarim()` | Okuma | Kullanıcının evcil hayvanları |
| `uygun_saatler(hizmetId, tarih)` | Okuma | O gün boş olan hekim ve saatler |
| `asi_takvimi(hayvanAdi)` | Okuma | Geçmiş ve yaklaşan aşılar |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, tarihSaat, not?)` | **Yazma** | "Bekliyor" durumunda randevu; çakışma varsa nedenini açıklar |
| `randevularim()` | Okuma | Kullanıcının randevuları |

### MCP Inspector ile Test

```bash
npx @modelcontextprotocol/inspector --web --transport http \
    --server-url http://localhost:5080/mcp \
    --header "Authorization: Bearer vk_xxxxxxxx"
```

| `asi_takvimi("Pamuk")` | `uygun_saatler` |
|---|---|
| ![](docs/screenshots/18-mcp-inspector-asi-takvimi.png) | ![](docs/screenshots/19-mcp-inspector-uygun-saatler.png) |
| **`randevu_olustur` – başarılı** | **`randevu_olustur` – çakışma** |
| ![](docs/screenshots/20-mcp-inspector-randevu-olustur.png) | ![](docs/screenshots/21-mcp-inspector-randevu-cakisma.png) |

### VS Code / Claude Desktop

Depodaki `.vscode/mcp.json` dosyası VS Code'a sunucuyu tanıtır; anahtar ilk bağlantıda sorulur. Claude Desktop için `mcp-remote` köprüsü kullanılabilir:

```json
{
  "mcpServers": {
    "vetklinik": {
      "command": "npx",
      "args": ["mcp-remote", "http://localhost:5080/mcp", "--header", "Authorization: Bearer vk_xxxxxxxx"]
    }
  }
}
```

---

## 8. Rol ve Yetki Özeti

| İşlem | Admin | Veteriner | Üye |
|---|:-:|:-:|:-:|
| Klinik, hizmet, uzmanlık, veteriner, müsaitlik CRUD | ✔ | | |
| Evcil hayvan CRUD | ✔ (hepsi) | görüntüleme (kendi hastaları) | ✔ (kendi) |
| Aşı kaydı CRUD | ✔ | ✔ (kendi hastaları) | görüntüleme |
| Randevu oluşturma | ✔ | | ✔ (kendi hayvanı) |
| Randevu onay / red | ✔ | ✔ (kendine alınan) | |
| Muayene notu | ✔ | ✔ (kendine alınan) | görüntüleme |
| Randevu iptal | ✔ | | ✔ (kendi) |
| Ciro raporu | ✔ | | |

---

## 9. Sunum / Demo Senaryosu

Yaklaşık 5–7 dakikalık canlı gösterim için önerilen sıra. Başlamadan önce `vetklinik.db` dosyası silinip uygulama yeniden çalıştırılırsa örnek veriler temiz hâliyle gelir. Hekimler: **Mert Aydın** hafta içi 10:00–18:00 ve cumartesi 10:00–14:00, **Elif Yıldız** hafta içi 09:00–13:00 ve 14:00–17:00 çalışır.

| # | Hesap | Ne gösterilir | Nereden |
|---|---|---|---|
| 1 | Üye – `ayse@ornek.com` | **Randevu al:** Pamuk + *Genel Muayene* + Mert Aydın + yarının (hafta içi) tarihi seçilir; boş saatler jQuery ile `/api/veterinerler/uygun` ucundan canlı gelir. 11:00 seçilip kaydedilir → randevu **Bekliyor** olarak listede görünür. | Randevular → Randevu Al |
| 2 | Üye – `ayse@ornek.com` | **Çakışma uyarısı:** Aynı hekim ve aynı gün için Karabaş ile **11:15** denenir. 30 dakikalık hizmet süresi 11:00–11:30 randevusuyla çakıştığı için kayıt yapılmaz ve nedeni yazılır. Klinik saatleri dışı (ör. 19:00) da denenebilir. | Randevular → Randevu Al |
| 3 | Üye – `ayse@ornek.com` | **Veri izolasyonu:** Adres çubuğuna Boncuk'un (başka üyenin hayvanı) id'si yazılır → **404**. | `/EvcilHayvanlar/Details/3` |
| 4 | Veteriner – `mert.vet@klinik.com` | **Onay:** Mert yalnızca kendisine alınan randevuları görür; 1. adımdaki randevuyu **Onayla** ile onaylar. (Admin hesabıyla aynı işlem *Admin Paneli → Genel Bakış* üzerinden tek tıkla da yapılabilir.) | Randevular |
| 5 | Veteriner – `mert.vet@klinik.com` | **Muayene notu:** Randevu detayında **Tamamla / Muayene Notu Gir** ile not yazılır; durum *Tamamlandı* olur. Üye hesabına dönüldüğünde not okunabilir ama düzenlenemez. | Randevular → Detay |
| 6 | Admin – `b231200037@sakarya.edu.tr` | **Admin paneli ve rapor:** Özet sayılar, bekleyen randevular, hizmet bazlı randevu/ciro raporu (LINQ `GroupBy`). Hizmet, veteriner, müsaitlik CRUD ekranları kısaca gezilir. | Admin Paneli menüsü |
| 7 | Üye – `ayse@ornek.com` | **MCP Inspector:** Profil sayfasında **Yeni Anahtar Üret** ile `vk_…` anahtarı alınır (yalnızca bir kez gösterilir). Aşağıdaki komutla Inspector açılır; `asi_takvimi("Pamuk")`, `uygun_saatler`, ardından `randevu_olustur` (önce boş bir saat, sonra dolu saat → çakışma mesajı) çalıştırılır. Anahtarsız istek **401** döner. | Profil + terminal |

```bash
npx @modelcontextprotocol/inspector --web --transport http \
    --server-url http://localhost:5080/mcp \
    --header "Authorization: Bearer vk_xxxxxxxx"
```

**Vurgulanacak nokta:** 1., 2. ve 7. adımdaki çakışma mesajları aynıdır, çünkü MVC sayfası, REST API ve MCP aracı aynı `RandevuService` kuralını çağırır (bkz. *3. Mimari*).
