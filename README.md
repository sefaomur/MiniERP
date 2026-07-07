# MiniERP - Full-Stack Yönetim Sistemi

Bu proje, modern yazılım mimarileri kullanılarak sıfırdan geliştirilmiş kapsamlı bir Kurumsal Kaynak Planlama (ERP) simülasyonudur.

## Kullanılan Teknolojiler

**Backend (.NET 10)**
* Clean Architecture (Domain, Application, Infrastructure, API)
* Entity Framework Core (Code-First) & SQL Server
* Multi-Tenant (Çok Kiracılı) Veri Güvenliği
* Database Transaction Yönetimi (İşlem Bütünlüğü)
* FluentValidation (Veri Doğrulama)

**Frontend (React & Vite)**
* TypeScript
* TanStack Query (React Query) ile State Management ve Caching
* Tailwind CSS & Lucide Icons
* Recharts ile Veri Görselleştirme

## Modüller
* **Dashboard:** Kapsamlı sistem özeti ve canlı KPI grafikleri.
* **Stok Yönetimi:** Ürünlerin, kritik stok seviyelerinin ve fiyatların yönetilmesi.
* **Cari Yönetimi:** Müşteri ve Tedarikçi kayıtlarının tutulması.
* **Stok Hareketleri:** İş kurallarına (eksi stoğa düşmeme) bağlı, transaction garantili giriş/çıkış işlemleri.