# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- Öğrenci No: b251200378
- Ad Soyad: Harun Yahya Akbulut
- Ders Grubu: A
- GitHub: https://github.com/HasChad/VeterinerKlinik

## Proje Tanıtımı

Tek bir veteriner kliniği için ASP.NET Core MVC (.NET 10) ile geliştirilmiş randevu ve hasta takip sistemi. Entity Framework Core (Code First), SQLite, Identity, Bootstrap 5 ve MCP C# SDK kullanılmıştır.

- **Admin:** hizmetleri, veterinerleri, müsaitlik saatlerini ve randevuları yönetir.
- **Veteriner:** randevuları onaylar veya reddeder, muayene notu ve aşı kaydı girer.
- **Üye:** evcil hayvanlarını kaydeder ve randevu alır.

Randevular hizmet süresi hesaba katılarak çakışma kontrolünden geçer. Klinik çalışma saatleri 09:00-18:00'dir.

## Kurulum

```bash
dotnet run
```

Veritabanı ilk çalıştırmada oluşturulur. Admin hesabı: `b251200378@sakarya.edu.tr` / `sau`

## Veritabanı Modeli

```mermaid
erDiagram
    KULLANICI ||--o{ EVCILHAYVAN : sahip
    KULLANICI |o--o| VETERINER : hesap
    VETERINER }o--o{ HIZMET : verir
    VETERINER ||--o{ MUSAITLIK : musait
    EVCILHAYVAN ||--o{ ASIKAYDI : asi
    EVCILHAYVAN ||--o{ RANDEVU : alir
    VETERINER ||--o{ RANDEVU : bakar
    HIZMET ||--o{ RANDEVU : icerir
```

## Ekran Görüntüleri

### Hizmetler
![Hizmetler](docs/hizmetler.png)

### Veterinerler
![Veterinerler](docs/veterinerler.png)

### Evcil hayvan ve aşılar
![Hayvan](docs/hayvan.png)

### Randevular
![Randevular](docs/randevular.png)

## REST API

| Metot | Adres | Yetki |
|---|---|---|
| GET | `/api/veterinerler` | Herkes |
| GET | `/api/uygun?hizmetId=1&tarih=2026-12-27` | Herkes |
| GET | `/api/hayvanlar/{id}/asilar` | Hayvan sahibi |
| GET | `/api/raporlar/hizmet` | Admin |
| POST | `/api/randevular` | API anahtarı |
| GET | `/api/token` | Giriş yapmış kullanıcı |

Örnek istek:

```
GET /api/uygun?hizmetId=1&tarih=2026-12-27
```

Örnek cevap (200, kısaltılmış):

```json
[{"veterinerId":1,"adSoyad":"ahmet mehmet","saatler":["09:00","09:15","09:30"]}]
```

## MCP Sunucusu

Adres: `/mcp` (Streamable HTTP). `Authorization: Bearer <anahtar>` başlığı zorunludur. Anahtar `/api/token` adresinden alınır ve 7 gün geçerlidir.

| Araç | İşlev |
|---|---|
| `hizmetler` | Hizmetleri listeler |
| `uygun_saatler` | Boş veteriner ve saatleri listeler |
| `asi_takvimi` | Kullanıcının hayvanının aşılarını döner |
| `randevu_olustur` | "Bekliyor" durumunda randevu oluşturur |

### MCP Inspector görüntüleri
![Aşı takvimi](docs/mcp-asi.png)

![Randevu oluşturma](docs/mcp-randevu.png)

![Çakışma uyarısı](docs/mcp-cakisma.png)
