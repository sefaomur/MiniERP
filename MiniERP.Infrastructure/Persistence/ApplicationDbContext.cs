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
    public DbSet<Category> Categories { get; set; }
    public DbSet<ProductAttribute> ProductAttributes { get; set; }
    public DbSet<ProductAttributeValue> ProductAttributeValues { get; set; }

    public DbSet<CustomerProductPrice> CustomerProductPrices { get; set; }

    public DbSet<Invoice> Invoices { get; set; }
    public DbSet<InvoiceLine> InvoiceLines { get; set; }
    public DbSet<TaxDefinition> TaxDefinitions { get; set; }
    public DbSet<StockMovementTax> StockMovementTaxes { get; set; }
    public DbSet<InvoiceLineTax> InvoiceLineTaxes { get; set; }
    public DbSet<Bom> Boms { get; set; }
    public DbSet<BomLine> BomLines { get; set; }
    public DbSet<BomOperation> BomOperations { get; set; }
    public DbSet<Operation> Operations { get; set; }
    public DbSet<SalesOrder> SalesOrders { get; set; }
    public DbSet<SalesOrderLine> SalesOrderLines { get; set; }
    public DbSet<PurchaseOrder> PurchaseOrders { get; set; }
    public DbSet<PurchaseOrderLine> PurchaseOrderLines { get; set; }
    public DbSet<ProductionOrder> ProductionOrders { get; set; }
    public DbSet<ProductionOrderLine> ProductionOrderLines { get; set; }
    public DbSet<ProductionOrderOperation> ProductionOrderOperations { get; set; }
    public DbSet<ProductionOrderConfirmation> ProductionOrderConfirmations { get; set; }
    public DbSet<InventoryLot> InventoryLots { get; set; }
    public DbSet<StockMovementLot> StockMovementLots { get; set; }
    public DbSet<DocumentSequence> DocumentSequences { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<Warehouse> Warehouses { get; set; }
    public DbSet<WorkCenter> WorkCenters { get; set; }
    public DbSet<ProductStock> ProductStocks { get; set; }
    public DbSet<StockTransfer> StockTransfers { get; set; }
    public DbSet<StockTransferLine> StockTransferLines { get; set; }
    public DbSet<Payment> Payments { get; set; }
    public DbSet<PaymentAllocation> PaymentAllocations { get; set; }
    public DbSet<TreasuryAccount> TreasuryAccounts { get; set; }
    public DbSet<AccountReconciliation> AccountReconciliations { get; set; }


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // --- KURAL 1: MULTI-TENANT GLOBAL FILTER ---
        modelBuilder.Entity<Product>().HasQueryFilter(p => p.TenantId == _currentTenantId);
        modelBuilder.Entity<StockMovement>().HasQueryFilter(s => s.TenantId == _currentTenantId);
        modelBuilder.Entity<Customer>().HasQueryFilter(c => c.TenantId == _currentTenantId);

        modelBuilder.Entity<Customer>(b =>
        {
            b.Property(c => c.Name).HasMaxLength(150);
            b.Property(c => c.Address).HasMaxLength(500);
            b.Property(c => c.City).HasMaxLength(100);
            b.Property(c => c.CreditLimit).HasPrecision(18, 2);
        });
        modelBuilder.Entity<User>().HasQueryFilter(u => u.TenantId == _currentTenantId);
        modelBuilder.Entity<Category>().HasQueryFilter(c => c.TenantId == _currentTenantId);
        modelBuilder.Entity<CustomerProductPrice>().HasQueryFilter(cpp => cpp.TenantId == _currentTenantId);
        modelBuilder.Entity<ProductAttribute>().HasQueryFilter(pa => pa.TenantId == _currentTenantId);
        modelBuilder.Entity<ProductAttributeValue>().HasQueryFilter(pav => pav.TenantId == _currentTenantId);
        modelBuilder.Entity<Invoice>().HasQueryFilter(i => i.TenantId == _currentTenantId);
        modelBuilder.Entity<InvoiceLine>().HasQueryFilter(il => il.TenantId == _currentTenantId);
        modelBuilder.Entity<TaxDefinition>().HasQueryFilter(t => t.TenantId == _currentTenantId);
        modelBuilder.Entity<StockMovementTax>().HasQueryFilter(t => t.TenantId == _currentTenantId);
        modelBuilder.Entity<InvoiceLineTax>().HasQueryFilter(t => t.TenantId == _currentTenantId);
        modelBuilder.Entity<Bom>().HasQueryFilter(b => b.TenantId == _currentTenantId);
        modelBuilder.Entity<BomLine>().HasQueryFilter(l => l.TenantId == _currentTenantId);
        modelBuilder.Entity<BomOperation>().HasQueryFilter(o => o.TenantId == _currentTenantId);
        modelBuilder.Entity<Operation>().HasQueryFilter(o => o.TenantId == _currentTenantId);
        modelBuilder.Entity<SalesOrder>().HasQueryFilter(o => o.TenantId == _currentTenantId);
        modelBuilder.Entity<SalesOrderLine>().HasQueryFilter(l => l.TenantId == _currentTenantId);
        modelBuilder.Entity<PurchaseOrder>().HasQueryFilter(o => o.TenantId == _currentTenantId);
        modelBuilder.Entity<PurchaseOrderLine>().HasQueryFilter(l => l.TenantId == _currentTenantId);
        modelBuilder.Entity<ProductionOrder>().HasQueryFilter(o => o.TenantId == _currentTenantId);
        modelBuilder.Entity<ProductionOrderLine>().HasQueryFilter(l => l.TenantId == _currentTenantId);
        modelBuilder.Entity<ProductionOrderOperation>().HasQueryFilter(o => o.TenantId == _currentTenantId);
        modelBuilder.Entity<ProductionOrderConfirmation>().HasQueryFilter(c => c.TenantId == _currentTenantId);
        modelBuilder.Entity<InventoryLot>().HasQueryFilter(l => l.TenantId == _currentTenantId);
        modelBuilder.Entity<StockMovementLot>().HasQueryFilter(l => l.TenantId == _currentTenantId);
        modelBuilder.Entity<DocumentSequence>().HasQueryFilter(s => s.TenantId == _currentTenantId);
        modelBuilder.Entity<AuditLog>().HasQueryFilter(a => a.TenantId == _currentTenantId);
        modelBuilder.Entity<Warehouse>().HasQueryFilter(w => w.TenantId == _currentTenantId);
        modelBuilder.Entity<WorkCenter>().HasQueryFilter(w => w.TenantId == _currentTenantId);
        modelBuilder.Entity<ProductStock>().HasQueryFilter(s => s.TenantId == _currentTenantId);
        modelBuilder.Entity<StockTransfer>().HasQueryFilter(t => t.TenantId == _currentTenantId);
        modelBuilder.Entity<StockTransferLine>().HasQueryFilter(l => l.TenantId == _currentTenantId);
        modelBuilder.Entity<Payment>().HasQueryFilter(p => p.TenantId == _currentTenantId);
        modelBuilder.Entity<PaymentAllocation>().HasQueryFilter(a => a.TenantId == _currentTenantId);
        modelBuilder.Entity<TreasuryAccount>().HasQueryFilter(a => a.TenantId == _currentTenantId);
        modelBuilder.Entity<AccountReconciliation>().HasQueryFilter(r => r.TenantId == _currentTenantId);

        modelBuilder.Entity<Product>()
            .HasIndex(p => new { p.TenantId, p.Sku })
            .IsUnique();

        modelBuilder.Entity<Product>()
            .Property(p => p.RowVersion)
            .IsRowVersion();

        modelBuilder.Entity<ProductStock>()
            .Property(s => s.RowVersion)
            .IsRowVersion();

        modelBuilder.Entity<Invoice>()
            .Property(i => i.RowVersion)
            .IsRowVersion();

        modelBuilder.Entity<SalesOrder>()
            .Property(o => o.RowVersion)
            .IsRowVersion();

        modelBuilder.Entity<ProductionOrder>()
            .Property(o => o.RowVersion)
            .IsRowVersion();

        modelBuilder.Entity<ProductionOrderOperation>()
            .Property(o => o.RowVersion)
            .IsRowVersion();

        modelBuilder.Entity<User>()
            .HasIndex(u => new { u.TenantId, u.Email })
            .IsUnique();

        modelBuilder.Entity<Invoice>()
            .HasIndex(i => new { i.TenantId, i.InvoiceNumber })
            .IsUnique();

        modelBuilder.Entity<Invoice>()
            .HasIndex(i => new { i.TenantId, i.CustomerId, i.ExternalInvoiceNumber, i.DocumentKind })
            .IsUnique()
            .HasFilter("[ExternalInvoiceNumber] IS NOT NULL");

        modelBuilder.Entity<Invoice>()
            .HasIndex(i => i.SourceWaybillId)
            .IsUnique()
            .HasFilter("[SourceWaybillId] IS NOT NULL");

        modelBuilder.Entity<Invoice>()
            .HasOne(i => i.SourceWaybill)
            .WithMany()
            .HasForeignKey(i => i.SourceWaybillId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Invoice>()
            .HasOne(i => i.SourcePurchaseOrder)
            .WithMany()
            .HasForeignKey(i => i.SourcePurchaseOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Invoice>()
            .HasIndex(i => i.SourcePurchaseOrderId)
            .HasFilter("[SourcePurchaseOrderId] IS NOT NULL");

        modelBuilder.Entity<Invoice>()
            .HasOne(i => i.SourceSalesOrder)
            .WithMany()
            .HasForeignKey(i => i.SourceSalesOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Invoice>()
            .HasIndex(i => i.SourceSalesOrderId)
            .HasFilter("[SourceSalesOrderId] IS NOT NULL");

        modelBuilder.Entity<Invoice>()
            .HasOne(i => i.SourceInvoice)
            .WithMany()
            .HasForeignKey(i => i.SourceInvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Invoice>()
            .HasIndex(i => i.SourceInvoiceId)
            .HasFilter("[SourceInvoiceId] IS NOT NULL");

        modelBuilder.Entity<InvoiceLine>()
            .HasIndex(l => l.StockMovementId)
            .IsUnique()
            .HasFilter("[StockMovementId] IS NOT NULL");

        modelBuilder.Entity<TaxDefinition>()
            .HasIndex(t => new { t.TenantId, t.Code })
            .IsUnique();

        modelBuilder.Entity<StockMovementTax>()
            .HasIndex(t => new { t.StockMovementId, t.TaxDefinitionId })
            .IsUnique();

        modelBuilder.Entity<InvoiceLineTax>()
            .HasIndex(t => new { t.InvoiceLineId, t.TaxDefinitionId })
            .IsUnique();

        modelBuilder.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<CustomerProductPrice>()
            .HasOne(cpp => cpp.Customer)
            .WithMany()
            .HasForeignKey(cpp => cpp.CustomerId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<CustomerProductPrice>()
            .HasOne(cpp => cpp.Product)
            .WithMany()
            .HasForeignKey(cpp => cpp.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // Ürün silinirse, ona ait özellik değerleri de SQL'den otomatik silinsin
        modelBuilder.Entity<ProductAttributeValue>()
            .HasOne(pav => pav.Product)
            .WithMany(p => p.AttributeValues)
            .HasForeignKey(pav => pav.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        // Kullanılan bir Özellik Tanımı (Master Data) silinmeye çalışılırsa SQL hata versin (Koruma)
        modelBuilder.Entity<ProductAttributeValue>()
            .HasOne(pav => pav.ProductAttribute)
            .WithMany()
            .HasForeignKey(pav => pav.ProductAttributeId)
            .OnDelete(DeleteBehavior.Restrict);

        // Ana ürün silinmeden önce varyantların kaldırılması gerekir (Restrict).
        modelBuilder.Entity<Product>()
            .HasOne(p => p.ParentProduct)
            .WithMany(p => p.Variants)
            .HasForeignKey(p => p.ParentProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // Bir ürün silinmek istenirse ve önceden yapılmış stok hareketleri (geçmişi) varsa, 
        // önce hareketlerin silinmesini zorunlu kıl. (Geçmiş muhasebe kayıtlarının bozulmaması için)
        modelBuilder.Entity<StockMovement>()
            .HasOne(sm => sm.Product)
            .WithMany()
            .HasForeignKey(sm => sm.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // Cari (Müşteri) silinse bile stok hareket kaydı kalsın, sadece müşteri bilgisi boşa düşsün (null olsun).
        modelBuilder.Entity<StockMovement>()
            .HasOne(sm => sm.Customer)
            .WithMany()
            .HasForeignKey(sm => sm.CustomerId)
            .OnDelete(DeleteBehavior.SetNull);

        // Fatura silinince kalemleri de silinsin.
        modelBuilder.Entity<Invoice>()
            .HasMany(i => i.Lines)
            .WithOne(l => l.Invoice)
            .HasForeignKey(l => l.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        // Faturası olan cari silinmeye çalışılırsa engellensin (geçmiş kayıt koruması).
        modelBuilder.Entity<Invoice>()
            .HasOne(i => i.Customer)
            .WithMany()
            .HasForeignKey(i => i.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Fatura kalemindeki ürün silinmeye çalışılırsa engellensin.
        modelBuilder.Entity<InvoiceLine>()
            .HasOne(l => l.Product)
            .WithMany()
            .HasForeignKey(l => l.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // Kaynak stok hareketi silinirse fatura kalemi finansal kayıt olarak kalır.
        modelBuilder.Entity<InvoiceLine>()
            .HasOne(l => l.StockMovement)
            .WithMany()
            .HasForeignKey(l => l.StockMovementId)
            .OnDelete(DeleteBehavior.SetNull);

        modelBuilder.Entity<StockMovement>()
            .HasMany(m => m.Taxes)
            .WithOne(t => t.StockMovement)
            .HasForeignKey(t => t.StockMovementId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<StockMovementTax>()
            .HasOne(t => t.TaxDefinition)
            .WithMany()
            .HasForeignKey(t => t.TaxDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<InvoiceLine>()
            .HasMany(l => l.Taxes)
            .WithOne(t => t.InvoiceLine)
            .HasForeignKey(t => t.InvoiceLineId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<InvoiceLineTax>()
            .HasOne(t => t.TaxDefinition)
            .WithMany()
            .HasForeignKey(t => t.TaxDefinitionId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Bom>()
            .HasIndex(b => new { b.TenantId, b.ProductId })
            .IsUnique();

        modelBuilder.Entity<Bom>()
            .HasOne(b => b.Product)
            .WithOne(p => p.Bom)
            .HasForeignKey<Bom>(b => b.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Bom>()
            .HasMany(b => b.Lines)
            .WithOne(l => l.Bom)
            .HasForeignKey(l => l.BomId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<BomLine>()
            .HasIndex(l => new { l.BomId, l.ComponentProductId })
            .IsUnique();

        modelBuilder.Entity<BomLine>()
            .HasOne(l => l.ComponentProduct)
            .WithMany()
            .HasForeignKey(l => l.ComponentProductId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<BomLine>()
            .HasOne(l => l.BackflushOperation)
            .WithMany()
            .HasForeignKey(l => l.BackflushOperationId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<BomLine>()
            .Property(l => l.Quantity)
            .HasPrecision(18, 4);

        modelBuilder.Entity<Bom>()
            .HasMany(b => b.Operations)
            .WithOne(o => o.Bom)
            .HasForeignKey(o => o.BomId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<BomOperation>()
            .HasIndex(o => new { o.BomId, o.OperationId })
            .IsUnique();

        modelBuilder.Entity<BomOperation>()
            .HasIndex(o => new { o.BomId, o.Sequence })
            .IsUnique();

        modelBuilder.Entity<BomOperation>()
            .HasOne(o => o.Operation)
            .WithMany()
            .HasForeignKey(o => o.OperationId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<BomOperation>()
            .HasOne(o => o.WorkCenter)
            .WithMany()
            .HasForeignKey(o => o.WorkCenterId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SalesOrder>()
            .HasIndex(o => new { o.TenantId, o.OrderNumber })
            .IsUnique();

        modelBuilder.Entity<SalesOrder>()
            .HasOne(o => o.Customer)
            .WithMany()
            .HasForeignKey(o => o.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SalesOrder>()
            .HasOne(o => o.LastFulfilledInvoice)
            .WithMany()
            .HasForeignKey(o => o.LastFulfilledInvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SalesOrder>()
            .HasOne(o => o.Warehouse)
            .WithMany()
            .HasForeignKey(o => o.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SalesOrder>()
            .HasMany(o => o.Lines)
            .WithOne(l => l.SalesOrder)
            .HasForeignKey(l => l.SalesOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<SalesOrderLine>()
            .HasOne(l => l.Product)
            .WithMany()
            .HasForeignKey(l => l.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SalesOrderLine>()
            .Property(l => l.UnitPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<PurchaseOrder>()
            .HasIndex(o => new { o.TenantId, o.OrderNumber })
            .IsUnique();

        modelBuilder.Entity<PurchaseOrder>()
            .HasOne(o => o.Supplier)
            .WithMany()
            .HasForeignKey(o => o.SupplierId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PurchaseOrder>()
            .HasOne(o => o.Warehouse)
            .WithMany()
            .HasForeignKey(o => o.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PurchaseOrder>()
            .HasOne(o => o.LastReceivedInvoice)
            .WithMany()
            .HasForeignKey(o => o.LastReceivedInvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PurchaseOrder>()
            .HasMany(o => o.Lines)
            .WithOne(l => l.PurchaseOrder)
            .HasForeignKey(l => l.PurchaseOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<PurchaseOrderLine>()
            .HasOne(l => l.Product)
            .WithMany()
            .HasForeignKey(l => l.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PurchaseOrderLine>()
            .Property(l => l.UnitPrice)
            .HasPrecision(18, 2);

        modelBuilder.Entity<ProductionOrder>()
            .HasIndex(o => new { o.TenantId, o.OrderNumber })
            .IsUnique();

        modelBuilder.Entity<ProductionOrder>()
            .HasOne(o => o.Product)
            .WithMany()
            .HasForeignKey(o => o.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ProductionOrder>()
            .HasOne(o => o.SalesOrder)
            .WithMany()
            .HasForeignKey(o => o.SalesOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ProductionOrder>()
            .HasOne(o => o.Warehouse)
            .WithMany()
            .HasForeignKey(o => o.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ProductionOrder>()
            .HasOne(o => o.ParentProductionOrder)
            .WithMany()
            .HasForeignKey(o => o.ParentProductionOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ProductionOrder>()
            .HasMany(o => o.Lines)
            .WithOne(l => l.ProductionOrder)
            .HasForeignKey(l => l.ProductionOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ProductionOrder>()
            .HasMany(o => o.Operations)
            .WithOne(op => op.ProductionOrder)
            .HasForeignKey(op => op.ProductionOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ProductionOrder>()
            .HasMany(o => o.Confirmations)
            .WithOne(c => c.ProductionOrder)
            .HasForeignKey(c => c.ProductionOrderId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ProductionOrderConfirmation>()
            .HasOne(c => c.ProductionOrderOperation)
            .WithMany()
            .HasForeignKey(c => c.ProductionOrderOperationId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ProductionOrderConfirmation>()
            .Property(c => c.ScrapReason)
            .HasMaxLength(200);

        modelBuilder.Entity<ProductionOrderConfirmation>()
            .Property(c => c.ReworkReason)
            .HasMaxLength(200);

        modelBuilder.Entity<ProductionOrderConfirmation>()
            .HasMany(c => c.StockMovements)
            .WithOne(m => m.ProductionOrderConfirmation)
            .HasForeignKey(m => m.ProductionOrderConfirmationId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<StockMovement>()
            .HasOne(m => m.ProductionOrder)
            .WithMany()
            .HasForeignKey(m => m.ProductionOrderId)
            .OnDelete(DeleteBehavior.Restrict);

        // İptal/iade ters kaydı özgün hareketi işaret eder; özgün hareket korunur.
        modelBuilder.Entity<StockMovement>()
            .HasOne(m => m.ReversalOfStockMovement)
            .WithMany()
            .HasForeignKey(m => m.ReversalOfStockMovementId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<WorkCenter>()
            .HasIndex(w => new { w.TenantId, w.Code })
            .IsUnique();

        modelBuilder.Entity<WorkCenter>()
            .Property(w => w.Code)
            .HasMaxLength(32);

        modelBuilder.Entity<WorkCenter>()
            .Property(w => w.CapacityPerHour)
            .HasPrecision(18, 2);

        modelBuilder.Entity<ProductionOrderOperation>()
            .HasIndex(op => new { op.ProductionOrderId, op.Sequence })
            .IsUnique();

        modelBuilder.Entity<ProductionOrderLine>()
            .HasOne(l => l.ComponentProduct)
            .WithMany()
            .HasForeignKey(l => l.ComponentProductId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<ProductionOrderLine>()
            .Property(l => l.QuantityPerUnit)
            .HasPrecision(18, 4);

        modelBuilder.Entity<InventoryLot>()
            .HasIndex(l => new { l.TenantId, l.ProductId, l.WarehouseId, l.LotNumber })
            .IsUnique();

        modelBuilder.Entity<InventoryLot>()
            .HasOne(l => l.Product)
            .WithMany(p => p.Lots)
            .HasForeignKey(l => l.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<InventoryLot>()
            .HasOne(l => l.Warehouse)
            .WithMany()
            .HasForeignKey(l => l.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<StockMovement>()
            .HasOne(m => m.Warehouse)
            .WithMany()
            .HasForeignKey(m => m.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Warehouse>()
            .HasIndex(w => new { w.TenantId, w.Code })
            .IsUnique();

        modelBuilder.Entity<Warehouse>()
            .Property(w => w.Code)
            .HasMaxLength(32);

        modelBuilder.Entity<ProductStock>()
            .HasIndex(s => new { s.TenantId, s.ProductId, s.WarehouseId })
            .IsUnique();

        modelBuilder.Entity<ProductStock>()
            .HasOne(s => s.Product)
            .WithMany()
            .HasForeignKey(s => s.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ProductStock>()
            .HasOne(s => s.Warehouse)
            .WithMany()
            .HasForeignKey(s => s.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<StockTransfer>()
            .HasIndex(t => new { t.TenantId, t.TransferNumber })
            .IsUnique();

        modelBuilder.Entity<StockTransfer>()
            .HasOne(t => t.FromWarehouse)
            .WithMany()
            .HasForeignKey(t => t.FromWarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<StockTransfer>()
            .HasOne(t => t.ToWarehouse)
            .WithMany()
            .HasForeignKey(t => t.ToWarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<StockTransferLine>()
            .HasOne(l => l.StockTransfer)
            .WithMany(t => t.Lines)
            .HasForeignKey(l => l.StockTransferId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<StockTransferLine>()
            .HasOne(l => l.Product)
            .WithMany()
            .HasForeignKey(l => l.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Payment>()
            .HasIndex(p => new { p.TenantId, p.PaymentNumber })
            .IsUnique();

        modelBuilder.Entity<Payment>()
            .HasOne(p => p.Customer)
            .WithMany()
            .HasForeignKey(p => p.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Payment>()
            .HasOne(p => p.Account)
            .WithMany()
            .HasForeignKey(p => p.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Payment>()
            .HasMany(p => p.Allocations)
            .WithOne(a => a.Payment)
            .HasForeignKey(a => a.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Payment>()
            .Property(p => p.ReferenceNumber)
            .HasMaxLength(64);

        modelBuilder.Entity<TreasuryAccount>(b =>
        {
            b.Property(a => a.Name).HasMaxLength(100);
            b.Property(a => a.AccountNumber).HasMaxLength(64);
            b.Property(a => a.Iban).HasMaxLength(34);
            b.HasIndex(a => new { a.TenantId, a.Name });
        });

        modelBuilder.Entity<AccountReconciliation>(b =>
        {
            b.Property(r => r.OpeningBalance).HasPrecision(18, 2);
            b.Property(r => r.ExpectedClosingBalance).HasPrecision(18, 2);
            b.Property(r => r.SystemClosingBalance).HasPrecision(18, 2);
            b.Property(r => r.Difference).HasPrecision(18, 2);
            b.Property(r => r.Notes).HasMaxLength(500);
            b.HasOne(r => r.Account)
                .WithMany()
                .HasForeignKey(r => r.AccountId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(r => new { r.AccountId, r.PeriodEnd });
        });

        // Mahsubu olan fatura silinmeye çalışılırsa engellensin.
        modelBuilder.Entity<PaymentAllocation>()
            .HasOne(a => a.Invoice)
            .WithMany()
            .HasForeignKey(a => a.InvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PaymentAllocation>()
            .HasIndex(a => new { a.PaymentId, a.InvoiceId })
            .IsUnique();

        modelBuilder.Entity<StockMovementLot>()
            .HasOne(l => l.StockMovement)
            .WithMany(m => m.Lots)
            .HasForeignKey(l => l.StockMovementId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<StockMovementLot>()
            .HasOne(l => l.InventoryLot)
            .WithMany()
            .HasForeignKey(l => l.InventoryLotId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<DocumentSequence>()
            .HasIndex(s => new { s.TenantId, s.DocumentType, s.Year })
            .IsUnique();

        modelBuilder.Entity<DocumentSequence>()
            .Property(s => s.DocumentType)
            .HasMaxLength(16);

        modelBuilder.Entity<AuditLog>()
            .HasIndex(a => new { a.TenantId, a.CreatedAt });

        modelBuilder.Entity<AuditLog>()
            .Property(a => a.Action)
            .HasMaxLength(64);

        modelBuilder.Entity<AuditLog>()
            .Property(a => a.EntityType)
            .HasMaxLength(64);

        modelBuilder.Entity<AuditLog>()
            .Property(a => a.EntityNumber)
            .HasMaxLength(64);

        modelBuilder.Entity<AuditLog>()
            .Property(a => a.Summary)
            .HasMaxLength(500);

        // Parasal alanlar için kesinlik.
        modelBuilder.Entity<Invoice>(b =>
        {
            b.Property(i => i.SubTotal).HasPrecision(18, 2);
            b.Property(i => i.TaxTotal).HasPrecision(18, 2);
            b.Property(i => i.GrandTotal).HasPrecision(18, 2);
            b.Property(i => i.PaidAmount).HasPrecision(18, 2);
            b.Property(i => i.AppliedToSourceAmount).HasPrecision(18, 2);
            b.Property(i => i.MatchNote).HasMaxLength(1000);
            b.Property(i => i.MatchOverrideReason).HasMaxLength(500);
        });
        modelBuilder.Entity<Payment>()
            .Property(p => p.Amount).HasPrecision(18, 2);
        modelBuilder.Entity<PaymentAllocation>()
            .Property(a => a.Amount).HasPrecision(18, 2);
        modelBuilder.Entity<InvoiceLine>(b =>
        {
            b.Property(l => l.UnitPrice).HasPrecision(18, 2);
            b.Property(l => l.OrderedUnitPrice).HasPrecision(18, 2);
            b.Property(l => l.TaxAmount).HasPrecision(18, 2);
            b.Property(l => l.LineTotal).HasPrecision(18, 2);
        });
        modelBuilder.Entity<ProductStock>()
            .Property(s => s.AverageCost).HasPrecision(18, 4);
        modelBuilder.Entity<StockMovement>(b =>
        {
            b.Property(m => m.UnitCost).HasPrecision(18, 4);
            b.Property(m => m.UnitPrice).HasPrecision(18, 2);
            b.Property(m => m.TaxAmount).HasPrecision(18, 2);
            b.Property(m => m.LineTotal).HasPrecision(18, 2);
        });
        modelBuilder.Entity<TaxDefinition>()
            .Property(t => t.DefaultValue).HasPrecision(18, 2);
        modelBuilder.Entity<StockMovementTax>(b =>
        {
            b.Property(t => t.AppliedValue).HasPrecision(18, 2);
            b.Property(t => t.TaxAmount).HasPrecision(18, 2);
        });
        modelBuilder.Entity<InvoiceLineTax>(b =>
        {
            b.Property(t => t.AppliedValue).HasPrecision(18, 2);
            b.Property(t => t.TaxAmount).HasPrecision(18, 2);
        });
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
                    // TenantId zaten atanmışsa (ör. kayıt sırasında oluşturulan kullanıcının
                    // kendi tenant'ı) koru; yalnızca boşsa aktif tenant'ı ata.
                    if (string.IsNullOrWhiteSpace(mustHaveTenant.TenantId))
                    {
                        mustHaveTenant.TenantId = _currentTenantId;
                    }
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