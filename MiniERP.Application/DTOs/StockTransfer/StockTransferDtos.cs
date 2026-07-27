using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.StockTransfer;

public class StockTransferLineDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductSku { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string? LotNumber { get; set; }
}

public class StockTransferDto
{
    public Guid Id { get; set; }
    public string TransferNumber { get; set; } = string.Empty;
    public Guid FromWarehouseId { get; set; }
    public string FromWarehouseName { get; set; } = string.Empty;
    public Guid ToWarehouseId { get; set; }
    public string ToWarehouseName { get; set; } = string.Empty;
    public StockTransferStatus Status { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public List<StockTransferLineDto> Lines { get; set; } = new();
}

public class CreateStockTransferLineDto
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public string? LotNumber { get; set; }
}

public class CreateStockTransferDto
{
    public Guid FromWarehouseId { get; set; }
    public Guid ToWarehouseId { get; set; }
    public string? Description { get; set; }
    public List<CreateStockTransferLineDto> Lines { get; set; } = new();
    /// <summary>true ise oluştururken hemen tamamlanır (stok hareketi yazar).</summary>
    public bool CompleteImmediately { get; set; } = true;
}
