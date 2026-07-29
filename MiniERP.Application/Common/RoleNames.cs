namespace MiniERP.Application.Common;

/// <summary>Tenant içi sabit roller. JWT ClaimTypes.Role ile bire bir eşleşir.</summary>
public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Sales = "Sales";
    public const string Purchasing = "Purchasing";
    public const string Warehouse = "Warehouse";
    public const string Production = "Production";
    public const string Accounting = "Accounting";

    public static readonly IReadOnlyList<string> All =
    [
        Admin,
        Sales,
        Purchasing,
        Warehouse,
        Production,
        Accounting
    ];

    public static bool IsValid(string? role) =>
        !string.IsNullOrWhiteSpace(role) && All.Contains(role, StringComparer.Ordinal);

    /// <summary>Master data yazma (kategori, özellik, vergi, operasyon, BOM yazma).</summary>
    public const string MasterDataWrite = Admin;

    /// <summary>Depo operasyonları.</summary>
    public const string WarehouseOps = $"{Admin},{Warehouse}";

    /// <summary>Satış belgeleri / siparişler.</summary>
    public const string SalesOps = $"{Admin},{Sales}";

    /// <summary>Satın alma belgeleri.</summary>
    public const string PurchasingOps = $"{Admin},{Purchasing}";

    /// <summary>Üretim emirleri.</summary>
    public const string ProductionOps = $"{Admin},{Production}";

    /// <summary>Faturalandırma (satış + alış + muhasebe).</summary>
    public const string InvoiceOps = $"{Admin},{Sales},{Purchasing},{Accounting}";

    /// <summary>MRP / planlama önerileri.</summary>
    public const string PlanningOps = $"{Admin},{Sales},{Purchasing},{Production}";

    /// <summary>Tahsilat / ödeme kaydı.</summary>
    public const string PaymentOps = $"{Admin},{Accounting}";

    /// <summary>Maliyet ve kârlılık raporları (maliyet verisi hassastır).</summary>
    public const string CostReportRead = $"{Admin},{Accounting}";

    /// <summary>Cari bakiye ve ekstre okuma.</summary>
    public const string PaymentRead = $"{Admin},{Accounting},{Sales},{Purchasing}";

    /// <summary>Cari kartlar.</summary>
    public const string CustomerOps = $"{Admin},{Sales},{Purchasing},{Accounting}";

    /// <summary>Ürün/stok okuma (operasyonel roller).</summary>
    public const string ProductRead =
        $"{Admin},{Sales},{Purchasing},{Warehouse},{Production},{Accounting}";

    /// <summary>Stok hareket listesi.</summary>
    public const string StockMovementRead =
        $"{Admin},{Warehouse},{Sales},{Purchasing},{Production},{Accounting}";
}
