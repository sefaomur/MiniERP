using Microsoft.EntityFrameworkCore;
using MiniERP.Domain.Common;
using MiniERP.Domain.Entities;


namespace MiniERP.Infrastructure.Persistence;

public class ApplicationDbContext : DbContext
{
    private readonly ITenantProvider _tenantProvider;
    private readonly string _currentTenantId;

    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, ITenantProvider tenantProvider)
        : base(options)
    {
        _tenantProvider = tenantProvider;
        _currentTenantId = _tenantProvider.GetTenantId();
    }

    // Veritabanındaki tablomuz
    public DbSet<Product> Products { get; set; }
    public DbSet<StockMovement> StockMovements { get; set; }
    public DbSet<Customer> Customers { get; set; }
    
    public DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // --- KURAL 1: MULTI-TENANT GLOBAL FILTER ---
        // Eğer veritabanı nesnesi IMustHaveTenant arayüzünü uyguluyorsa, 
        // yapılan tüm sorgulara otomatik olarak "TenantId == _currentTenantId" filtresini ekle.
        modelBuilder.Entity<Product>().HasQueryFilter(p => p.TenantId == _currentTenantId);

        // StockMovement tablosu için de tenant güvenliğini sağlıyoruz
        modelBuilder.Entity<StockMovement>().HasQueryFilter(s => s.TenantId == _currentTenantId);

        // Customer tablosu için tenant filtresi
        modelBuilder.Entity<Customer>().HasQueryFilter(c => c.TenantId == _currentTenantId);

        modelBuilder.Entity<User>().HasQueryFilter(u => u.TenantId == _currentTenantId);

        // Dinamik özellikleri (JSON string) veritabanında düzgün saklamak için ayar yapabiliriz.
        modelBuilder.Entity<Product>()
            .Property(p => p.AdditionalProperties)
            .HasColumnType("nvarchar(max)"); // SQL Server için büyük metin/JSON alanı
    }

    // Veritabanına kaydetme (Save) tetiklendiğinde araya giriyoruz
    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        // Kaydedilmek üzere sırada bekleyen (Ekleme veya Güncelleme aşamasındaki) nesneleri yakala
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = DateTime.UtcNow;

                // Eğer nesne çok kiracılı yapıyı destekliyorsa, TenantId'yi otomatik ata
                if (entry.Entity is IMustHaveTenant mustHaveTenant)
                {
                    mustHaveTenant.TenantId = _currentTenantId;
                }
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = DateTime.UtcNow;
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}