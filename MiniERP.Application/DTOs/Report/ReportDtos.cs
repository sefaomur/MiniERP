namespace MiniERP.Application.DTOs.Report;

public class StockValuationLineDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public Guid WarehouseId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public int Quantity { get; set; }

    /// <summary>Hareketli ortalama birim maliyet.</summary>
    public decimal AverageCost { get; set; }
    public decimal StockValue { get; set; }

    /// <summary>Güncel satış fiyatı (liste fiyatı).</summary>
    public decimal SalesPrice { get; set; }
    public decimal PotentialRevenue { get; set; }
    public decimal PotentialMargin { get; set; }
}

public class StockValuationDto
{
    public int TotalQuantity { get; set; }
    public decimal TotalStockValue { get; set; }
    public decimal TotalPotentialRevenue { get; set; }
    public decimal TotalPotentialMargin { get; set; }

    /// <summary>Maliyeti henüz oluşmamış (ortalama maliyeti 0) stok satırı sayısı.</summary>
    public int MissingCostLineCount { get; set; }
    public List<StockValuationLineDto> Lines { get; set; } = new();
}

public class ProfitabilityLineDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int SoldQuantity { get; set; }

    /// <summary>KDV hariç satış hasılatı.</summary>
    public decimal Revenue { get; set; }

    /// <summary>Satılan malın maliyeti (COGS).</summary>
    public decimal Cost { get; set; }
    public decimal GrossMargin { get; set; }
    public decimal MarginPercent { get; set; }
}

public class ProfitabilityDto
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalCost { get; set; }
    public decimal TotalMargin { get; set; }
    public decimal MarginPercent { get; set; }
    public List<ProfitabilityLineDto> Lines { get; set; } = new();
}
