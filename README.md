# MiniERP - Multi-Tenant SaaS Yönetim Sistemi

MiniERP, çok kiracılı (Multi-Tenant) mimari standartlarına uygun, Clean Architecture prensipleriyle geliştirilmiş bir kurumsal kaynak planlama (ERP) platformudur.

## Öne Çıkan Özellikler

* **Stok maliyetlendirme:** Depo bazlı **hareketli ortalama maliyet**. Alış girişinde alış fiyatı, üretim girişinde bileşen maliyetlerinin toplamı ortalama maliyeti günceller; çıkış hareketi o anki maliyetle damgalanır (COGS). Depolar arası transfer maliyeti taşır (kâr/zarar üretmez). Dashboard stok değeri maliyetten hesaplanır; **Maliyet / Kâr** raporlarında stok değerleme ve ürün kârlılığı (hasılat − COGS) sunulur.
* **Belge numaralandırma:** Tenant + yıl + belge tipi bazlı sıralı numaralar (`SAT-2026-000001`). Tipler: ALS/AIR (alış), SAT/SIR (satış), SIP (satış siparişi), ASP (satın alma siparişi), URE (üretim), TRS (transfer), THS (tahsilat), ODM (ödeme).
* **Audit trail:** Oluşturma, onay, iptal, silme ve kullanıcı değişiklikleri `AuditLogs` tablosuna yazılır. Admin: `GET /api/audit-logs`.
* **Yetkilendirme (RBAC):** Roller — **Admin**, **Sales**, **Purchasing**, **Warehouse**, **Production**, **Accounting**. Admin, tenant içinden kullanıcı ekleyip rol atar / pasifleştirir. API ve menü rol bazlı kısıtlanır.
* **Veri İzolasyonu:** Her işletme kayıt sırasında benzersiz bir `TenantId` alır. Tenant bilgisi JWT claim'inden okunur; EF Core Global Query Filters ile veritabanı seviyesinde izolasyon sağlanır.
* **Dashboard:** Toplam stok değeri, tahsil edilecek / ödenecek tutarlar, kritik stok uyarıları ve haftalık satış grafiği gibi KPI'lar sunar.
* **Stok Yönetimi:** Ana ürün / varyant yapısı, dinamik ürün özellikleri (EAV) ve kategori bazlı ürün yönetimi. Ürün türleri: **Hammadde**, **Yarı mamül**, **Mamül**, **Sarf**. İsteğe bağlı **parti (lot) takibi**: satın alma onayında parti no (+ opsiyonel SKT); satış/üretim çıkışında FEFO; üretim girişi otomatik parti.
* **Reçete (BOM):** Yarı mamül ve mamül için bileşen listesi tanımlanabilir (hammadde / yarı mamül / sarf). Operasyon adımları (sıra + süre dk) ayrı tanımlanıp reçeteye bağlanır; toplam süre adımların toplamıdır.
* **Üretim Emirleri:** Reçetesi ve en az bir operasyonu olan ürün için üretim emri. Operasyonlarda **kısmi miktar** bildirilir (ör. 30 montaj, 10 sevkiyat). Son adımda bildirilen miktar kadar bileşen düşer / mamül artar. Sevkiyat ≤ önceki adım ≤ emir miktarı.
* **Planlama (MRP):** Taslak/onaylı satış siparişi ATP eksikleri; reçete patlatma (max 5 seviye) ile üretim veya satın alma önerisi. Taslak üretim emri / PO oluşturulabilir. Zaman fazı / lead time yoktur.
* **Satın Alma Siparişleri (PO):** Taslak → Onay → Mal kabul (`AIR`, kısmi destekli) → Depo Onayı’nda stok/lot girişi. Ad-hoc ALS/AIR belgeleri ayrı kalır.
* **Satış Siparişleri:** Müşteri talebi; **onayda ATP rezervasyonu** (depo bazlı `ProductStock.ReservedQuantity`). Onaylı siparişten **Sevk oluştur** → irsaliye (`PendingWarehouse`); fiziksel stok **Depo Onayı**nda düşer ve rezervasyon kapanır. İptal rezervasyonu serbest bırakır. Eksik satırdan **Üretim emri** açılabilir.
* **Satın Alma, Satış ve Depo Onayı:** Satın alma/satış belgeleri (fatura veya irsaliye) kaydedilir; stok ancak **Depo Onayı** sonrası uygulanır. Depo sayım işlemleri anında stok günceller.
* **Çoklu Vergi Yönetimi:** KDV, ÖTV ve sabit tutarlı vergiler tenant bazında tanımlanabilir. Varsayılan değerler işlem formuna otomatik gelir ve işlem özelinde değiştirilebilir.
* **Belge + Stok Ayrımı:** Satış/satın alma belgesi oluşturulunca durum `PendingWarehouse` olur; depocu onaylayınca stok hareketleri yazılır ve durum `Issued` olur. Kesilmiş **satış veya alış** irsaliyesinden fatura (`SAT`/`ALS`) stoksuz oluşturulur.
* **Cari Yönetimi:** Müşteri ve tedarikçi kayıtları; cariye özel ürün fiyatları tanımlanabilir.
* **Tahsilat / Ödeme (AR-AP):** Müşteriden tahsilat (`THS`) ve tedarikçiye ödeme (`ODM`). Tutar açık faturalara **otomatik (en eski önce)** veya **elle** mahsup edilir; fatura kalanı sıfırlanınca durumu otomatik `Paid` olur. Mahsup edilmeyen kısım cari **avansı** olarak kalır. Kayıt silinince mahsuplar geri alınır ve fatura yeniden açılır. Cari **bakiye listesi** ve **ekstre** (borç / alacak / yürüyen bakiye) sunulur; Dashboard'da alacak ve borç toplamları görünür.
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
8. **Depo Onayı** ekranından belgeyi inceleyip onaylayın (stok güncellenir; parti takibi açık satın alma kalemlerinde parti no zorunlu).
9. Kesilmiş satış veya alış irsaliyesi için **Faturalandırma** ekranından **İrsaliyeden fatura oluştur** ile mali faturayı kesin (stok tekrar hareket etmez).
10. **Depo Sayım** ekranında manuel stok düzeltmelerini yönetin (parti takibi açıksa girişte parti zorunlu; çıkışta boş = FEFO; depo seçilebilir).
11. İkinci bir depo için **Depolar** ekranından kayıt açın; **Depo Transferleri** ile ANA → diğer depo taşıyın (`TRS-…`).
12. Eksik mamül için **Üretim Emirleri** oluşturun → Serbest bırak → detaydan operasyonlara kısmi miktar bildirin (stok son adımda, bildirilen kadar; mamül partisi otomatik).
13. Oluşan kayıtları **Ürün Hareketleri** ve **Faturalandırma** ekranlarından izleyin.

### Depocu ve diğer roller

Kayıt her zaman `Admin` oluşturur. Diğer kullanıcıları **Kullanıcılar** ekranından (yalnızca Admin) ekleyin veya:

```http
POST /api/Users
{ "fullName": "...", "email": "...", "password": "...", "role": "Warehouse" }
```

Roller: `Admin`, `Sales`, `Purchasing`, `Warehouse`, `Production`, `Accounting`.

Pasif kullanıcı giriş yapamaz. Tenant’ta en az bir aktif Admin kalmalıdır.

Depocu giriş yaptığında **Depo Onayı** (ve yetkili olduğu depo ekranlarını) görür. Onay API’si: `POST /api/invoices/{id}/warehouse-approve` (roller: `Warehouse`, `Admin`). İsteğe bağlı gövde: `{ "lineLots": [{ "invoiceLineId", "lotNumber", "expiryDate?" }] }` — parti takibi açık satın alma kalemleri için zorunlu.

## Ana API Uçları

- `GET/POST/PUT /api/warehouses` — Depolar (yazma: Admin)
- `GET/POST /api/stock-transfers` (+ complete/cancel) — Depo transferi
- `GET /api/audit-logs` — Son işlem kayıtları (Admin; `?take=100`)
- `GET/POST/PUT /api/users` — Tenant kullanıcıları (yalnızca Admin; `GET /api/users/roles`)
- `POST /api/purchase-documents` — Satın alma belgesi (stoksuz, PendingWarehouse)
- `POST /api/sales-documents` — Satış belgesi (stoksuz, PendingWarehouse)
- `POST /api/invoices/{id}/warehouse-approve` — Depo onayı; stok hareketlerini uygular (body: `lineLots` opsiyonel/zorunlu)
- `GET /api/products/{id}/lots` — Ürün parti stokları
- `POST /api/invoices/{waybillId}/create-from-waybill` — Kesilmiş satış veya alış irsaliyesinden fatura (stoksuz)
- `POST /api/stockmovements` — Yalnızca depo sayım/düzeltme
- `GET /api/planning/suggestions` — MRP önerileri (BOM patlatma; Admin/Sales/Purchasing/Production)
- `GET /api/reports/stock-valuation` — Stok değerleme (hareketli ortalama maliyet; Admin/Accounting)
- `GET /api/reports/profitability?from=&to=` — Ürün kârlılığı (hasılat − COGS; Admin/Accounting)
- `GET/POST/DELETE /api/payments` — Tahsilat / ödeme (yazma: Admin/Accounting)
- `GET /api/payments/balances` — Cari bakiye listesi (faturalanan − ödenen)
- `GET /api/payments/statement/{customerId}` — Cari ekstre (borç / alacak / yürüyen bakiye)
- `GET /api/payments/open-invoices/{customerId}?direction=1|2` — Mahsup için kalanı olan faturalar
- `GET/POST/PUT/DELETE /api/purchase-orders` — Satın alma siparişleri (+ confirm/cancel/receive; kısmi mal kabul)
- `GET/POST/PUT/DELETE /api/sales-orders` — Satış siparişleri (+ confirm/cancel/fulfill/availability); onayda ATP rezervasyonu
- `GET/POST/DELETE /api/production-orders` — Üretim emirleri (+ release/cancel)
- `POST /api/production-orders/{id}/operations/{operationId}/complete` — Operasyona miktar bildir `{ quantity }` (son adımda orantılı stok)
- `GET/PUT/DELETE /api/boms/by-product/{productId}` — Reçete (bileşen + operasyonlar; Admin yazma)
- `GET/POST/PUT/DELETE /api/operations` — Operasyon tanımları (Admin yazma)

## Proje Yapısı

- `MiniERP.Domain` — Entities, enums
- `MiniERP.Application` — Services, DTOs, validators, exceptions
- `MiniERP.Infrastructure` — DbContext, repositories, migrations
- `MiniERP.API` — Controllers, middleware, JWT
- `MiniERP.Tests` — Unit testler
- `minierp-frontend` — React SPA
