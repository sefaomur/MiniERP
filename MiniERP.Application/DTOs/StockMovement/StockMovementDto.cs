using MiniERP.Domain.Enums;
using MiniERP.Application.DTOs.TaxDefinition;

namespace MiniERP.Application.DTOs.StockMovement;

public class StockMovementDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public Guid WarehouseId { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public Guid? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public StockMovementType Type { get; set; }
    public StockMovementCategory Category { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public List<AppliedTaxDto> Taxes { get; set; } = new();
    public decimal TaxAmount { get; set; }
    public decimal LineTotal { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
}
