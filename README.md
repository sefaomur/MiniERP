# MiniERP - Full-Stack Yönetim Sistemi

Bu proje, modern yazılım mimarileri kullanılarak sıfırdan geliştirilmiş kapsamlı bir Kurumsal Kaynak Planlama (ERP) simülasyonudur.

## 🚀 Kullanılan Teknolojiler

**Backend (.NET 10)**
* Clean Architecture (Domain, Application, Infrastructure, API)
* Entity Framework Core (Code-First) & SQL Server
* Multi-Tenant (Çok Kiracılı) Veri Güvenliği
* Database Transaction Yönetimi (İşlem Bütünlüğü)
* FluentValidation ile Veri Doğrulama

**Frontend (React & Vite)**
* TypeScript
* TanStack Query (React Query) ile State Management ve Caching
* Tailwind CSS & Lucide Icons ile Modern UI Tasarımı
* Recharts ile Veri Görselleştirme
* Axios ile API İletişimi

## 📦 Modüller
* Dashboard: Kapsamlı sistem özeti ve canlı KPI grafikleri.
* Stok Yönetimi: Ürünlerin, kritik stok seviyelerinin ve fiyatların yönetilmesi.
* Cari Yönetimi: Müşteri ve Tedarikçi kayıtlarının tutulması.
* Stok Hareketleri: İş kurallarına (eksi stoğa düşmeme) bağlı, transaction garantili giriş/çıkış işlemleri.

---

## 🛠️ Kurulum ve Çalıştırma

Projeyi kendi bilgisayarınızda yerel olarak (localhost) çalıştırmak için aşağıdaki adımları takip edebilirsiniz.

### Ön Koşullar
Bilgisayarınızda şunların kurulu olduğundan emin olun:
* .NET 10 SDK
* Node.js (v18 veya üzeri)
* SQL Server (LocalDB veya tam sürüm)

### 1. Backend'i (API) Ayağa Kaldırma

1. Terminal açın ve projenin ana dizinine gidin.
2. Veritabanı bağlantı ayarlarını kontrol edin. Proje varsayılan olarak appsettings.json içinde yerel SQL Server'a bağlanacak şekilde ayarlanmıştır.
3. Veritabanını oluşturmak ve tabloları eklemek için (eğer henüz yapılmadıysa) Migration işlemini uygulayın:
   dotnet ef database update --project MiniERP.Infrastructure --startup-project MiniERP.API
4. Backend projesini çalıştırın:
   dotnet run --project MiniERP.API
5. API başarıyla çalıştığında, tarayıcınızdan Swagger arayüzüne giderek uç noktaları (endpoints) test edebilirsiniz. (Örn: http://localhost:5227/swagger)

### 2. Frontend'i (Kullanıcı Arayüzü) Ayağa Kaldırma

Backend arka planda çalışmaya devam ederken, yeni bir terminal penceresi açın.

1. Frontend klasörünün içine girin:
   cd minierp-frontend
2. Gerekli kütüphaneleri (bağımlılıkları) indirin:
   npm install
3. React uygulamasını başlatın:
   npm run dev
4. Terminalde size verilen yerel adresi (genellikle http://localhost:5173/) tarayıcınızda açın.

Not: Frontend uygulaması (Axios), backend ile iletişim kurmak için src/services/api.ts dosyası içindeki baseURL adresini kullanır. Eğer backend farklı bir portta çalışıyorsa, bu dosyadaki port numarasını kendi backend portunuzla güncelleyebilirsiniz.