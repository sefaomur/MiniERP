using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities;

public class StockTransfer : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public string TransferNumber { get; set; } = string.Empty;
    public Guid FromWarehouseId { get; set; }
    public Warehouse? FromWarehouse { get; set; }
    public Guid ToWarehouseId { get; set; }
    public Warehouse? ToWarehouse { get; set; }
    public StockTransferStatus Status { get; set; } = StockTransferStatus.Draft;
    public string? Description { get; set; }
    public DateTime? CompletedAt { get; set; }
    public ICollection<StockTransferLine> Lines { get; set; } = new List<StockTransferLine>();
}

public class StockTransferLine : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public Guid StockTransferId { get; set; }
    public StockTransfer? StockTransfer { get; set; }
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public int Quantity { get; set; }
    public string? LotNumber { get; set; }
    public Guid? IssueMovementId { get; set; }
    public Guid? EntryMovementId { get; set; }
}
