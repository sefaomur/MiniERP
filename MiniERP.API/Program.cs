using MiniERP.Application;
using MiniERP.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Frontend'den gelen isteklere izin veriyoruz
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173") // React uygulamamızın adresi
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// --- 1. SİSTEME GEREKLİ SERVİSLERİ EKLİYORUZ ---
// Controller sınıflarımızı (ProductsController vb.) .NET'e tanıtıyoruz.
builder.Services.AddControllers(); 

// Swagger (Test Arayüzü) için gerekli servisleri ekliyoruz.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Kendi yazdığımız katmanların servislerini ekliyoruz
builder.Services.AddHttpContextAccessor();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// --- 2. UYGULAMA ÇALIŞIRKEN KULLANILACAK ARAKATMANLAR (MIDDLEWARE) ---
// Sadece geliştirme (Development) ortamındayken Swagger test ekranını aç
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Güvenlik uyarısı almamak için HTTPS yönlendirmesini şimdilik kapalı tutuyoruz
// app.UseHttpsRedirection(); 

// CORS politikasını aktif ediyoruz (Authorization'dan önce olmalı)
app.UseCors("AllowFrontend");

app.UseAuthorization();

// En kritik kısım: Sisteme gelen istekleri (Örn: /api/products) bizim yazdığımız Controller'lara yönlendir.
app.MapControllers(); 

app.Run();