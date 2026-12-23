# Studio Management API

**Konu:** Pilates ve hareket stüdyosu (MOVA Studio) yönetimi. Bu repo, yönetim panelinin arkasındaki **.NET 10 Web API**'dir. Üyeler, salonlar, eğitmenler, ders türleri, ders programı, ders kayıtları (bekleme listesiyle), aidatlar, eğitmen ücretleri, tahsilat raporları, ekipman ve duyurular yönetilir. Veriler **Supabase PostgreSQL**'de tutulur. React arayüzü (ayrı repo) veriye yalnızca bu API üzerinden ulaşır.

İlişkili repo: **Studio Management UI** (React). Hocanın başlangıç README'si: [`docs/BASLANGIC-README.md`](docs/BASLANGIC-README.md).

## Başlangıç reposu ve katkılarım

**Başlangıç: `studio-management-api-v5` (hazır gelen kısımlar)**
- Üye ekleme, listeleme, düzenleme, silme; üyeye ders türü atama; aylık ücret ve dönem aidatını okuma/güncelleme
- Salon, eğitmen, ders türü ekleme, listeleme, silme; eğitmen ücreti güncelleme
- Oturum (ders programı) ekleme, listeleme, düzenleme, silme; Genel Bakış özeti
- Controller → Service → Repository yapısı, Memory ve Postgres depoları, Swagger, `01`–`03` SQL betikleri, giriş doğrulama kuralları (`InputRules`)

**Benim eklediklerim ve değiştirdiklerim**

| Alan | Değişiklik | Başlıca dosyalar |
|---|---|---|
| Salon, eğitmen, ders türü | `PUT` ile **düzenleme**; salona **kontenjan**; salon silme mesajı "oturumları başka salona taşıyın" der | `CatalogService`, `*Controller`, `RoomRequest` |
| Ders kayıtları | Üye–oturum kaydı `/api/registrations`; kontenjan dolunca **bekleme listesi**; kayıt kalkınca sıradaki otomatik kayda alınır; kayıt kaldırma yalnızca bağı siler | `SessionService`, `RegistrationsController`, `PostgresStudioRepository.AddRegistration/RemoveRegistration` |
| Oturum | Aynı salon + tarih + saat çakışması **409** | `SessionService.ValidateAndMap` |
| Aidat | Dönem listesi tek sorguda (`GET /api/dues/{yyyy-MM}`), aidat **silme**, son ödeme ve tahsilat tarihi, üye detayı için `GET /api/members/{id}/dues` | `MemberService`, `ReportsController` |
| Raporlar | `GET /api/reports/collections?type=weekly\|monthly&date=` (tahsilat ve bekleyen ayrı), `GET /api/reports/occupancy` (doluluk) | `MemberService.GetCollections`, `OperationsService.GetOccupancy` |
| Ekipman ve duyurular (ek özelliğim: tablolar ve API) | Tam CRUD; salonda ekipman varsa salon silinemez (409) | `OperationsService`, `OperationsController` |
| Doğrulama | Ad alanlarında yalnızca harf, bakım tarihi sırası, metinlerde en az bir harf | `InputRules`, `OperationsService` |
| Veritabanı | `04_features.sql`, `05_extras.sql` | `database/` |

## Mimari (katmanlar)
Controller isteği alır, Service iş kuralını uygular, Repository veritabanı işlemini yapar.

```
HTTP isteği -> Controller (yönlendirme, HTTP kodu) -> Service (doğrulama, iş kuralı) -> IStudioRepository -> Postgres / Memory
```
- `Controllers/`: ince; yalnızca Service çağırır, `IStudioRepository` kullanmaz.
- `Services/`: `MemberService`, `SessionService`, `CatalogService`, `OperationsService`; SQL içermez. Hatalar `ValidationException` (400), `KeyNotFoundException` (404), `ConflictException` (409) olarak fırlatılır ve tek yerden HTTP yanıtına çevrilir.
- `Repositories/`: `PostgresStudioRepository` (Npgsql, parametreli SQL), `MockStudioRepository` (bellek, testler ve ilk çalıştırma için). İş kuralı içermez.
- Örnek akış: `DELETE /api/rooms/{id}` -> `CatalogService.DeleteRoom` (oturum veya ekipman varsa `ConflictException`, yani 409) -> `repository.DeleteRoom`.

## Veritabanı ilişkileri (Supabase, `studio` şeması)
| Tablo | Anahtarlar ve ilişkiler |
|---|---|
| `rooms` | `capacity` (kontenjan) |
| `trainers` | saatlik ücret |
| `lesson_types` | |
| `sessions` | `lesson_type_id`, `room_id`, `trainer_id` -> ilgili tablolar |
| `members` | aylık aidat tutarı |
| `enrollments` | `member_id` -> members, `lesson_type_id` -> lesson_types |
| `membership_dues` | `member_id` -> members; `(member_id, period)` benzersiz; `due_date`, `paid_at` |
| `session_registrations` | `member_id` -> members, `session_id` -> sessions (**ON DELETE CASCADE**); `status`: Registered / Waitlisted |
| `equipment` | `room_id` -> rooms |
| `announcements` | |

Veri kalıcıdır: API yeniden başlatılsa da kayıtlar Supabase'den okunur. API, tablolara yalnızca `studio_backend` rolüyle, RLS politikalarıyla erişir; `anon` ve `authenticated` rollerinin yetkisi kaldırılmıştır.

## Rapor yöntemi ve performans planı
Toplamlar **veritabanında tek `SUM(...) FILTER` sorgusuyla** hesaplanır; satırlar çekilip API'de toplanmaz. `paid_at` ve `due_date` alanlarına kısmi indeks konmuştur. Aidat listesi N+1 yerine tek istekle (`/api/dues/{dönem}`) gelir.
- **Tahsilat:** ödeme tarihi seçilen hafta/ayda olan ödenmiş aidatlar.
- **Bekleyen:** aralık sonuna kadar vadesi gelmiş, ödenmemiş aidatlar. Tahsilata eklenmez.
- Örnek: biri ödenmiş, biri bekleyen iki adet 1.000 TL aidat -> tahsilat 1.000 TL, bekleyen 1.000 TL.

## Kurulum ve çalıştırma
Ön koşul: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

**1) Supabase**
1. Supabase'de yeni proje açın. **SQL Editor**'de sırayla çalıştırın: `database/01_schema.sql`, `02_seed.sql`, `03_catalog_write.sql`, `04_features.sql`, `05_extras.sql`.
2. Backend rolüne parola verin: `ALTER ROLE studio_backend PASSWORD 'GUCLU-PAROLA';`
3. **Connect** -> *Session pooler* adresini alın. Kullanıcı adı `studio_backend.<proje-ref>` biçimindedir.

**2) Bağlantıyı gizli saklayın** (kodda veya GitHub'da parola bulunmaz):
```
dotnet user-secrets set "Storage:Provider" "Postgres"
dotnet user-secrets set "ConnectionStrings:StudioDatabase" "Host=<pooler-adresi>;Port=5432;Database=postgres;Username=studio_backend.<proje-ref>;Password=<parola>;SSL Mode=Require;Trust Server Certificate=true"
```
**3) Çalıştırma**
```
dotnet run --launch-profile http
```
Swagger: http://localhost:5050/swagger. Başlangıçta tablolar kontrol edilir; eksik tablo varsa anlaşılır bir hata verilir.

Bağlantı ayarlanmazsa API bellek modunda çalışır (veri kalıcı değildir).

## Uç noktalar
| Alan | İstekler |
|---|---|
| Üyeler | `GET/POST /api/members`, `GET/PUT/DELETE /api/members/{id}`, `GET/PUT /api/members/{id}/lessons`, `GET/PUT /api/members/{id}/monthly-fee` |
| Aidat | `GET /api/dues/{yyyy-MM}`, `GET /api/members/{id}/dues`, `GET/PUT/DELETE /api/members/{id}/dues/{yyyy-MM}` |
| Salon / ders türü | `GET/POST /api/rooms`, `PUT/DELETE /api/rooms/{id}` (aynısı `/api/lesson-types`) |
| Eğitmen | `GET/POST /api/trainers`, `PUT/DELETE /api/trainers/{id}`, `GET/PUT /api/trainers/{id}/fee` |
| Oturum | `GET/POST /api/sessions`, `GET/PUT/DELETE /api/sessions/{id}` |
| Ders kaydı | `GET/POST /api/registrations`, `DELETE /api/sessions/{sessionId}/members/{memberId}` |
| Raporlar | `GET /api/reports/collections`, `GET /api/reports/occupancy` |
| Ekipman / duyuru | `GET/POST /api/equipment`, `PUT/DELETE /api/equipment/{id}` (aynısı `/api/announcements`) |

## Doğrulama ve test
- Üye ve eğitmen adı: yalnızca harf. Salon, ders türü, ekipman adı: yalnızca harf. Tutar: sayı, 0–1.000.000. Kontenjan 1–500. Aynı kurallar arayüzde de uygulanır.
- HTTP yanıtları: `201` oluşturma, `204` silme, `400` geçersiz giriş, `404` kayıt yok, `409` çakışma (kullanımdaki salon, dolu zaman dilimi, tekrar kayıt).
- Elle test: Swagger'da isteği çalıştırın, sonucu Supabase **Table Editor**'de `studio` şemasında kontrol edin; API'yi yeniden başlatıp veriyi tekrar okuyun.
