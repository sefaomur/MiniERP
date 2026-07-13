using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.StockMovement;

public class CreateStockMovementDto
{
    public Guid ProductId { get; set; }
    public Guid? CustomerId { get; set; }
    public StockMovementType Type { get; set; } // 🌟 DOĞRU TİP BURADA
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public string? Description { get; set; }
}