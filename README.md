# MiniERP - Multi-Tenant SaaS Yönetim Sistemi

MiniERP, çok kiracılı (Multi-Tenant) mimari standartlarına uygun, Clean Architecture prensipleriyle geliştirilmiş bir kurumsal kaynak planlama (ERP) platformudur.

## Öne Çıkan Özellikler

* **Veri İzolasyonu:** Her işletme kayıt sırasında benzersiz bir `TenantId` alır. Tenant bilgisi JWT claim'inden okunur; EF Core Global Query Filters ile veritabanı seviyesinde izolasyon sağlanır.
* **Dashboard:** Toplam stok değeri, kritik stok uyarıları ve haftalık satış grafiği gibi KPI'lar sunar.
* **Stok Yönetimi:** Ana ürün / varyant yapısı, dinamik ürün özellikleri (EAV) ve kategori bazlı ürün yönetimi. Ürün türleri: **Hammadde**, **Yarı mamül**, **Mamül**, **Sarf**.
* **Reçete (BOM):** Yarı mamül ve mamül için bileşen listesi tanımlanabilir (hammadde / yarı mamül / sarf). Operasyon adımları (sıra + süre dk) ayrı tanımlanıp reçeteye bağlanır; toplam süre adımların toplamıdır. Üretim emri ve stok tüketimi henüz yoktur.
* **Satın Alma, Satış ve Depo Onayı:** Satın alma/satış belgeleri (fatura veya irsaliye) kaydedilir; stok ancak **Depo Onayı** sonrası uygulanır. Depo sayım işlemleri anında stok günceller.
* **Çoklu Vergi Yönetimi:** KDV, ÖTV ve sabit tutarlı vergiler tenant bazında tanımlanabilir. Varsayılan değerler işlem formuna otomatik gelir ve işlem özelinde değiştirilebilir.
* **Belge + Stok Ayrımı:** Satış/satın alma belgesi oluşturulunca durum `PendingWarehouse` olur; depocu onaylayınca stok hareketleri yazılır ve durum `Issued` olur.
* **Cari Yönetimi:** Müşteri ve tedarikçi kayıtları; cariye özel ürün fiyatları tanımlanabilir.
* **Kategori & Ürün Özellikleri:** Master data yönetimi frontend üzerinden yapılabilir (Admin rolü gerekir).
* **Hata Yönetimi:** Özel exception sınıfları ve global middleware ile RFC 7807 uyumlu API hata yanıtları.

## Kullanılan Teknolojiler

**Backend:** .NET 10, EF Core, JWT, BCrypt, FluentValidation, Swagger

**Frontend:** React 19, TypeScript, Vite, Tailwind CSS, TanStack React Query, Axios

## Kurulum

### Gereksinimler
- .NET 10 SDK
- Node.js v18+
- SQL Server veya LocalDB

### Veritabanı ve API

```bash
dotnet restore
dotnet ef database update --project MiniERP.Infrastructure --startup-project MiniERP.API
dotnet run --project MiniERP.API
```

API: `http://localhost:5227`

### JWT Secret

`JwtSettings:Secret` değerini User Secrets veya ortam değişkeni ile tanımlayın:

```bash
dotnet user-secrets set "JwtSettings:Secret" "YOUR_STRONG_SECRET" --project MiniERP.API
```

Secret en az 32 karakter olmalıdır. Placeholder veya eksik secret ile uygulama başlamaz.

### Frontend

```bash
cd minierp-frontend
npm install
npm run dev
```

Frontend: `http://localhost:5173`

### Testler

```bash
dotnet test MiniERP.Tests/MiniERP.Tests.csproj
```

## İlk Kullanım

1. Swagger'dan `POST /api/Auth/register` ile kayıt olun (her hesap için ayrı tenant oluşturulur).
2. Frontend'den giriş yapın.
3. **Kategoriler** ve **Ürün Özellikleri** sayfalarından master data tanımlayın.
4. **Stok Yönetimi** üzerinden ürün ve varyantları ekleyin.
5. **Cari Yönetimi** üzerinden cari ve isteğe bağlı özel fiyatları tanımlayın.
6. **Vergi Tanımları** üzerinden kullanılacak vergileri ve varsayılan değerlerini belirleyin.
7. **Satın Alma** veya **Satış** ekranında belge oluşturun (stok henüz değişmez; durum: Depo onayı bekliyor).
8. **Depo Onayı** ekranından belgeyi onaylayın (stok güncellenir).
9. **Depo Sayım** ekranında manuel stok düzeltmelerini yönetin.
10. Oluşan kayıtları **Ürün Hareketleri** ve **Faturalandırma** ekranlarından izleyin.

### Depocu rolü

Kayıt her zaman `Admin` oluşturur. Depocu için Users tablosunda `Role` değerini `Warehouse` yapın (aynı tenant):

```sql
UPDATE Users SET Role = N'Warehouse' WHERE Email = N'depocu@ornek.com';
```

Depocu giriş yaptığında yalnızca **Depo Onayı** ekranını görür. Onay API’si: `POST /api/invoices/{id}/warehouse-approve` (roller: `Warehouse`, `Admin`).

## Ana API Uçları

- `POST /api/purchase-documents` — Satın alma belgesi (stoksuz, PendingWarehouse)
- `POST /api/sales-documents` — Satış belgesi (stoksuz, PendingWarehouse)
- `POST /api/invoices/{id}/warehouse-approve` — Depo onayı; stok hareketlerini uygular
- `POST /api/stockmovements` — Yalnızca depo sayım/düzeltme
- `GET/PUT/DELETE /api/boms/by-product/{productId}` — Reçete (bileşen + operasyonlar; Admin yazma)
- `GET/POST/PUT/DELETE /api/operations` — Operasyon tanımları (Admin yazma)

## Proje Yapısı

- `MiniERP.Domain` — Entities, enums
- `MiniERP.Application` — Services, DTOs, validators, exceptions
- `MiniERP.Infrastructure` — DbContext, repositories, migrations
- `MiniERP.API` — Controllers, middleware, JWT
- `MiniERP.Tests` — Unit testler
- `minierp-frontend` — React SPA
