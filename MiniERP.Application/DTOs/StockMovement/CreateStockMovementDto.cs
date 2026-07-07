using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.StockMovement;

public class CreateStockMovementDto
{
    public Guid ProductId { get; set; }
    public MovementType Type { get; set; }
    public int Quantity { get; set; }
    public string? Description { get; set; }
}