using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.Planning;

public enum PlanningAction
{
    Purchase = 1,
    Produce = 2
}

public class PlanningSuggestionDto
{
    public PlanningAction Action { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public ProductType ProductType { get; set; }
    /// <summary>Önerilen üretim / satın alma miktarı (eksik).</summary>
    public int Quantity { get; set; }
    public int AvailableQty { get; set; }

    /// <summary>Açık satın alma / üretim emirlerinden bu ihtiyaca mahsup edilen miktar.</summary>
    public int IncomingQty { get; set; }
    public int RequiredQty { get; set; }
    public Guid? WarehouseId { get; set; }
    public string? WarehouseName { get; set; }
    public Guid? SalesOrderId { get; set; }
    public string? SalesOrderNumber { get; set; }
    public Guid? ParentProductId { get; set; }
    public string? ParentProductName { get; set; }
    public int Depth { get; set; }
}

public class PlanningResultDto
{
    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public int SalesOrderCount { get; set; }
    public List<PlanningSuggestionDto> Suggestions { get; set; } = new();
}
