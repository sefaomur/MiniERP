# MiniERP - Multi-Tenant SaaS Yönetim Sistemi

MiniERP, çok kiracılı (Multi-Tenant) mimari standartlarına uygun, Clean Architecture prensipleriyle geliştirilmiş bir kurumsal kaynak planlama (ERP) platformudur. Proje; stok yönetimi, cari takibi, esnek ürün nitelendirmeleri ve işletmeye özel fiyatlandırma süreçlerinin güvenli ve izole bir şekilde yönetilmesini sağlar.

## 🛠️ Öne Çıkan Mimari Özellikler

* **Veri İzolasyonu (Multi-Tenancy):** Sisteme kayıt olan her işletme benzersiz bir `TenantId` ile temsil edilir. Entity Framework Core "Global Query Filters" altyapısı kullanılarak veritabanı seviyesinde tam izolasyon sağlanır; kiracılar yalnızca kendi verilerine erişebilir.
* **Kategori Yönetimi (Master Data):** Ürün gruplandırmaları metin tabanlı alanlar yerine, bağımsız ve ilişkisel bir Kategori tablosu üzerinden yönetilir.
* **Dinamik Ürün Özellikleri ve Versiyonlama (EAV Mimarisi):** İşletmeler kendi sektör veya ürün gruplarına özgü nitelik tanımlamalarını (Örn: Renk, Beden, İşlemci Tipi) versiyon kontrollü (`v1`, `v2`) olarak dinamik şekilde sisteme kaydedebilir. Bu tanımlar ürün kartlarıyla esnek bir şekilde ilişkilendirilir.
* **Cari Bazlı Fiyatlandırma:** Standart ürün liste fiyatlarının yanı sıra, belirli müşterilere (cari) yönelik özel fiyat matrisleri tanımlanabilir. Satış süreçlerinde sistem öncelikle müşteriye özel tanımlanmış fiyat listesini referans alır.
* **Gelişmiş Form ve Veri Yönetimi:** Stok ve cari modüllerinde tam CRUD (Ekleme, Listeleme, Güncelleme, Silme) işlevleri asenkron durum yönetimleri (Edit Mode) ile entegre çalışır.

---

## 🚀 Kullanılan Teknolojiler

**Backend (API - Clean Architecture)**
- .NET 10 (Web API)
- Entity Framework Core (SQL Server / LocalDB)
- JWT (JSON Web Token) Kimlik Doğrulama & Yetkilendirme
- BCrypt Şifre Güvenliği
- Swagger / OpenAPI Dokümantasyonu

**Frontend (Kullanıcı Arayüzü)**
- React 18 (TypeScript)
- Vite (Derleme Araç Seti)
- Tailwind CSS & Lucide React (Arayüz Tasarımı ve İkon Seti)
- TanStack React Query (Veri Önbellekleme, Senkronizasyon ve Sunucu Durum Yönetimi)
- Axios (Merkezi HTTP İstekleri ve Interceptor Yönetimi)
- React Router DOM (Korumalı Rotalama)

---

## 📁 Katmanlı Proje Yapısı

- **MiniERP.Domain:** Temel iş varlıkları (Entities - User, Product, Category, Customer, ProductAttribute vb.), veri sözleşmeleri ve çoklu kiracı arayüzleri.
- **MiniERP.Application:** İş kuralları (Services), Veri Transfer Nesneleri (DTOs), doğrulama kuralları (FluentValidation) ve repository arayüzleri.
- **MiniERP.Infrastructure:** Veritabanı bağlamı (DbContext), Veritabanı Göçleri (Migrations), EF Core Repository implementasyonları ve kiracı sağlayıcı servisler.
- **MiniERP.API:** Sunucu katmanı; Controller sınıfları, JWT konfigürasyonu ve bağımlılık enjeksiyonları (Dependency Injection).
- **minierp-frontend:** Bileşen tabanlı, optimize edilmiş Single Page Application (SPA) arayüzü.

---

## 💻 Kurulum ve Çalıştırma

### Sistem Gereksinimleri
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) (v18 veya üzeri)
- SQL Server ya da LocalDB instance'ı

### 1. Veritabanı ve API Katmanını Başlatma
Terminal üzerinden projenin ana dizinine gidin ve aşağıdaki komutları çalıştırın:

```bash
# Bağımlılıkları geri yükleyin
dotnet restore

# Veritabanını en güncel şemaya göre oluşturun/güncelleyin
dotnet ef database update --project MiniERP.Infrastructure --startup-project MiniERP.API

# Projeyi çalıştırın
dotnet run --project MiniERP.API

```

API servisi varsayılan olarak `http://localhost:5227` adresinde ayağa kalkacaktır.

### 2. Frontend Katmanını Başlatma

Yeni bir terminal penceresi açarak arayüz dizinine geçiş yapın:

```bash
cd minierp-frontend
npm install
npm run dev

```

Kullanıcı arayüzü varsayılan olarak `http://localhost:5173` adresinde çalışacaktır.

---

## 🔑 Kullanım Senaryosu ve İlk Giriş

Sistem korumalı rotalara sahip olduğundan, geçerli bir oturum açma belirteci (JWT) olmadan panellere erişim engellenir. Sistemi test etmek için aşağıdaki adımları izleyebilirsiniz:

### Adım 1: Yeni Kiracı (Tenant) Kaydı

1. Tarayıcınız üzerinden Swagger arayüzüne gidin: `http://localhost:5227/swagger`
2. **Auth** başlığı altındaki `POST /api/Auth/register` ucunu açın.
3. İlgili parametreleri (`fullName`, `email`, `password`, `tenantId`) doldurarak isteği yürütün (Execute).
4. `200 OK` yanıtı, kiracının ve kullanıcının sisteme başarıyla kaydedildiğini gösterir.

### Adım 2: Panale Giriş ve Veri Akışı

1. `http://localhost:5173` adresinden uygulamayı açın.
2. Swagger üzerinden kaydettiğiniz e-posta ve şifre bilgileriyle sisteme giriş yapın.
3. Başarılı kimlik doğrulamasının ardından sistem sizi **Dashboard** paneline yönlendirecektir.
4. **Stok Yönetimi** ve **Cari Yönetimi** sayfalarını kullanmadan önce, Swagger üzerinden işletmenize ait temel tanımları (Kategoriler ve Ürün Özellikleri) oluşturmanız, ilişkisel veri yapısının doğru çalışması için önerilir.

---