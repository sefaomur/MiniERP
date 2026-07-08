# MiniERP - Multi-Tenant SaaS Yönetim Sistemi

MiniERP, modern web teknolojileri kullanılarak geliştirilmiş, çok kiracılı (Multi-Tenant) mimariye sahip kapsamlı bir kurumsal kaynak planlama (ERP) projesidir. Sistem; stok takibi, cari (müşteri) yönetimi ve depo hareketleri gibi temel ERP süreçlerini güvenli bir şekilde yönetmeyi sağlar.

## 🚀 Kullanılan Teknolojiler

**Backend (API - Clean Architecture)**
- .NET 10 (Web API)
- Entity Framework Core (SQL Server / LocalDB)
- JWT (JSON Web Token) Kimlik Doğrulama
- BCrypt Şifreleme
- Swagger / OpenAPI

**Frontend (Kullanıcı Arayüzü)**
- React 18 (TypeScript)
- Vite (Hızlı Derleme Aracı)
- Tailwind CSS & Lucide React (Modern UI Tasarımı)
- TanStack React Query (Gelişmiş Veri Önbellekleme ve Yönetimi)
- Axios (Merkezi İstek ve Interceptor Yönetimi)
- React Router DOM (Korumalı Rotalar)

---

## 🛠️ Kurulum ve Çalıştırma

Projeyi bilgisayarınızda çalıştırmak için aşağıdaki adımları izleyin:

### 1. Gereksinimler
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js](https://nodejs.org/) (v18 veya üzeri)
- SQL Server veya LocalDB

### 2. Backend'i (API) Ayağa Kaldırma
Terminali açın ve projenin ana dizininde aşağıdaki komutları sırasıyla çalıştırın:

1. `cd MiniERP.API`
2. `dotnet restore` (Gerekli paketleri indirir)
3. `dotnet run --project MiniERP.API` (Uygulamayı başlatır)

API varsayılan olarak `http://localhost:5227` adresinde çalışacaktır.

### 3. Frontend'i (Arayüz) Ayağa Kaldırma
Yeni bir terminal penceresi açın ve şu komutları çalıştırın:

1. `cd minierp-frontend`
2. `npm install` (Gerekli kütüphaneleri kurar)
3. `npm run dev` (Arayüzü başlatır)

Frontend varsayılan olarak `http://localhost:5173` adresinde çalışacaktır.

---

## 🔑 Sisteme Nasıl Giriş Yapılır? (Kullanıcı Oluşturma)

Sistemde güvenli rotalama (Protected Routes) bulunduğu için üye olmadan veya giriş yapmadan Dashboard'a erişemezsiniz. İlk kullanıcıyı oluşturmak ve sisteme girmek için şu adımları izleyin:

### Adım 1: Yeni Bir Kullanıcı (Tenant) Kaydetme
1. Backend çalışırken tarayıcınızdan Swagger arayüzüne gidin: `http://localhost:5227/swagger`
2. Sayfadaki **Auth** bölümü altındaki `POST /api/Auth/register` ucunu bulun ve "Try it out" butonuna tıklayın.
3. Aşağıdaki gibi kendinize ait bilgileri doldurup "Execute" butonuna basın:
   {
     "fullName": "Kendi Adınız",
     "email": "ornek@sirket.com",
     "password": "GuvenliSifre123!",
     "tenantId": "Firma_A_A.Ş."
   }
4. Eğer 200 (OK) yanıtını alırsanız, kullanıcınız veritabanına başarıyla kaydedilmiş demektir.

### Adım 2: Arayüzden Sisteme Giriş
1. Tarayıcınızdan Frontend uygulamasının adresine gidin: `http://localhost:5173`
2. Karşınıza modern "MiniERP Sistemine Giriş" ekranı çıkacaktır.
3. Swagger'da kayıt olurken kullandığınız e-posta adresini ve şifreyi girerek "Sisteme Giriş Yap" butonuna tıklayın.
4. Başarılı girişte sistem token'ı tarayıcıya (LocalStorage) kaydedecek ve sizi doğrudan **Dashboard (Kontrol Paneli)** ekranına yönlendirecektir.
5. Sol menünün (Sidebar) en altındaki profil kartında isminizi, firmanızı (TenantId) ve rolünüzü görebilirsiniz.

---

## 🛡️ Güvenlik ve Multi-Tenant (Çoklu Kiracı) Mimarisi

Sistem **Multi-Tenant** mantığıyla çalışır. Bunun anlamı şudur:
- Sisteme kayıt olan her kullanıcının bir `TenantId`'si (Firma/Şube Kodu) vardır.
- Müşteriler, Ürünler ve Stok Hareketleri kaydedilirken arka planda otomatik olarak o anki kullanıcının `TenantId`'si ile etiketlenir.
- Veriler listelenirken **Global Query Filters** (Entity Framework) sayesinde herkes sadece kendi firmasına (`TenantId`) ait verileri görebilir. Veri sızıntısı imkansızdır.
- Tüm istekler Frontend'den (Axios Interceptor) otomatik olarak "Bearer Token" ile gönderilir ve Backend tarafından doğrulanır.

---

## 📁 Proje Yapısı (Clean Architecture)

- **MiniERP.Domain:** Veritabanı varlıkları (Entities) ve temel arayüzler (Tenant sağlayıcılar vb.).
- **MiniERP.Application:** İş kuralları (Services), DTO'lar, FluentValidation kuralları ve dışa açık Interface'ler.
- **MiniERP.Infrastructure:** Veritabanı bağlamı (DbContext), Repository uygulamaları (EF Core) ve kimlik/tenant doğrulama sistemleri.
- **MiniERP.API:** Dış dünyaya açılan kapı; Controller'lar, Swagger ayarları ve JWT konfigürasyonları.
- **minierp-frontend:** React 18 ile yazılmış kullanıcı dostu, tek sayfalık (SPA) modern arayüz.