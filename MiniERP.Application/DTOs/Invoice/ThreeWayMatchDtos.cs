using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.Invoice;

public class ThreeWayMatchLineDto
{
    public Guid InvoiceLineId { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int OrderedQuantity { get; set; }
    public int ReceivedQuantity { get; set; }
    public int InvoicedQuantity { get; set; }
    public decimal OrderedUnitPrice { get; set; }
    public decimal InvoicedUnitPrice { get; set; }
    public int QuantityVariance { get; set; }
    public decimal PriceVariance { get; set; }
    public decimal PriceVariancePercent { get; set; }
    public bool IsBlocking { get; set; }
    public string? Note { get; set; }
}

public class ThreeWayMatchResultDto
{
    public Guid WaybillId { get; set; }
    public Guid? PurchaseOrderId { get; set; }
    public string? PurchaseOrderNumber { get; set; }
    public bool IsMatched { get; set; }
    public bool HasBlockingVariance { get; set; }
    public bool RequiresOverrideReason { get; set; }
    public ThreeWayMatchStatus SuggestedStatus { get; set; }
    public string Summary { get; set; } = string.Empty;
    public List<ThreeWayMatchLineDto> Lines { get; set; } = new();
}
