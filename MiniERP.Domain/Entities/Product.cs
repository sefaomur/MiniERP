using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

public class Product : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int CriticalStockLevel { get; set; }
    
    // Anlık stok miktarını tuttuğumuz yer
    public int CurrentStock { get; set; } 

    // Dinamik Ürün Özellikleri (JSON olarak veritabanına kaydedeceğiz)
    // Örn: {"Renk": "Kırmızı", "Beden": "M", "Uzunluk": "120cm"}
    public string? AdditionalProperties { get; set; } 
}