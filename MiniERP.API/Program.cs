using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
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

// Controller sınıflarımızı .NET'e tanıtıyoruz.
builder.Services.AddControllers(); 

// Swagger (Test Arayüzü) için gerekli servisleri ekliyoruz.
builder.Services.AddEndpointsApiExplorer();

// --- 1. SİHRİLİ KISIM: SWAGGER KİLİT (AUTHORIZE) AYARLARI ---
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "MiniERP API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Token'ınızı buraya yapıştırın. Örnek: Bearer {token}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// --- 2. SİHRİLİ KISIM: JWT KİMLİK DOĞRULAMA (AUTHENTICATION) AYARLARI ---
var secretKey = builder.Configuration["JwtSettings:Secret"];
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
            ValidAudience = builder.Configuration["JwtSettings:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey!))
        };
    });

// Kendi yazdığımız katmanların servislerini ekliyoruz
builder.Services.AddHttpContextAccessor();
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

// Sadece geliştirme (Development) ortamındayken Swagger test ekranını aç
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// CORS politikasını aktif ediyoruz
app.UseCors("AllowFrontend");

// --- 3. SİHRİLİ KISIM: GÜVENLİK ARAKATMANLARI ---
// DİKKAT: Sıralama çok kritiktir!
app.UseAuthentication(); // Önce kimlik doğrulanır (Sen kimsin? Token'ın var mı?)
app.UseAuthorization();  // Sonra yetki verilir (İçeri girmeye iznin var mı?)

// İstekleri Controller'lara yönlendir.
app.MapControllers(); 

app.Run();