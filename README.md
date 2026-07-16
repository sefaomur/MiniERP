# MiniERP - Multi-Tenant SaaS Yönetim Sistemi

MiniERP, çok kiracılı (Multi-Tenant) mimari standartlarına uygun, Clean Architecture prensipleriyle geliştirilmiş bir kurumsal kaynak planlama (ERP) platformudur.

## Öne Çıkan Özellikler

* **Veri İzolasyonu:** Her işletme kayıt sırasında benzersiz bir `TenantId` alır. Tenant bilgisi JWT claim'inden okunur; EF Core Global Query Filters ile veritabanı seviyesinde izolasyon sağlanır.
* **Dashboard:** Toplam stok değeri, kritik stok uyarıları ve haftalık satış grafiği gibi KPI'lar sunar.
* **Stok Yönetimi:** Ana ürün / varyant yapısı, dinamik ürün özellikleri (EAV) ve kategori bazlı ürün yönetimi.
* **Satın Alma, Satış ve Depo Sayım:** Satın alma/satış işlemleri belge (header) + çoklu satır (sepet) + tek kaydet akışıyla yürütülür; sayım işlemleri ayrı ekran üzerinden yönetilir.
* **Çoklu Vergi Yönetimi:** KDV, ÖTV ve sabit tutarlı vergiler tenant bazında tanımlanabilir. Varsayılan değerler işlem formuna otomatik gelir ve işlem özelinde değiştirilebilir.
* **Otomatik Faturalandırma:** Satış/satın alma belgeleri tek transaction içinde stok hareketleri + fatura üretir. Satın almada tedarikçi fatura numarası benzersiz kontrol edilir.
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

Production ortamında `JwtSettings:Secret` değerini ortam değişkeni veya User Secrets ile tanımlayın:

```bash
dotnet user-secrets set "JwtSettings:Secret" "YOUR_STRONG_SECRET" --project MiniERP.API
```

Development ortamında secret **asla repoya commit edilmez**. Yerel kurulum:

```bash
copy MiniERP.API\\appsettings.Development.json.example MiniERP.API\\appsettings.Development.json
dotnet user-secrets set "JwtSettings:Secret" "YOUR_STRONG_SECRET" --project MiniERP.API
```

`appsettings.Development.json` `.gitignore` içindedir; gerçek secret yalnızca User Secrets veya ortam değişkeninde tutulmalıdır.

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
7. **Satın Alma** veya **Satış** ekranında cari, belge bilgileri ve birden fazla ürün satırı girip tek seferde kaydedin.
8. **Depo Sayım** ekranında manuel stok düzeltmelerini yönetin.
9. Oluşan kayıtları **Ürün Hareketleri** ve **Faturalandırma** ekranlarından izleyin.

## Ana API Uçları

- `POST /api/purchase-documents` — Çok satırlı satın alma belgesi oluşturur (stok girişleri + alış faturası)
- `POST /api/sales-documents` — Çok satırlı satış belgesi oluşturur (stok çıkışları + satış faturası)
- `POST /api/stockmovements` — Tek satırlı hareket (özellikle depo sayım/düzeltme için)
- `GET /api/invoices` — Fatura listesi

## Proje Yapısı

- `MiniERP.Domain` — Entities, enums
- `MiniERP.Application` — Services, DTOs, validators, exceptions
- `MiniERP.Infrastructure` — DbContext, repositories, migrations
- `MiniERP.API` — Controllers, middleware, JWT
- `MiniERP.Tests` — Unit testler
- `minierp-frontend` — React SPA
