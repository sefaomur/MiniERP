using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.ProductionOrder;

public class ProductionOrderLineDto
{
    public Guid Id { get; set; }
    public Guid ComponentProductId { get; set; }
    public string ComponentProductName { get; set; } = string.Empty;
    public decimal QuantityPerUnit { get; set; }
    public int RequiredQuantity { get; set; }
    public int ReservedQuantity { get; set; }
    public int IssuedQuantity { get; set; }
    public Guid? BackflushOperationId { get; set; }
    public int? CurrentStock { get; set; }
}

public class ProductionOrderOperationDto
{
    public Guid Id { get; set; }
    public Guid OperationId { get; set; }
    public string OperationName { get; set; } = string.Empty;
    public Guid? WorkCenterId { get; set; }
    public string? WorkCenterCode { get; set; }
    public string? WorkCenterName { get; set; }
    public int Sequence { get; set; }
    public int DurationMinutes { get; set; }
    public int CompletedQuantity { get; set; }
    public int ScrappedQuantity { get; set; }
    public int ReworkedQuantity { get; set; }
    /// <summary>Bu adımda daha bildirilebilecek azami iyi ürün miktarı.</summary>
    public int MaxCompletableQuantity { get; set; }
    /// <summary>Bu adımda bildirilebilecek azami fire (WIP'te bekleyen).</summary>
    public int MaxScrapableQuantity { get; set; }
    /// <summary>Bu adımda önceki operasyona geri gönderilebilecek azami yeniden iş.</summary>
    public int MaxReworkableQuantity { get; set; }
    /// <summary>Önceki adımda tamamlanıp bu adımda henüz işlenmeyen (WIP).</summary>
    public int InWipQuantity { get; set; }
    public ProductionOrderOperationStatus Status { get; set; }
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class ProductionOrderConfirmationDto
{
    public Guid Id { get; set; }
    public Guid ProductionOrderOperationId { get; set; }
    public string OperationName { get; set; } = string.Empty;
    public int Sequence { get; set; }
    public int Quantity { get; set; }
    public int ScrapQuantity { get; set; }
    public string? ScrapReason { get; set; }
    public int ReworkQuantity { get; set; }
    public string? ReworkReason { get; set; }
    public Guid? UserId { get; set; }
    public bool IsReversed { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ProductionOrderDto
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductSku { get; set; } = string.Empty;
    public bool ProductTrackLots { get; set; }
    public Guid WarehouseId { get; set; }
    public string? WarehouseName { get; set; }
    public int Quantity { get; set; }
    public int ProducedQuantity { get; set; }
    public int ScrappedQuantity { get; set; }
    public int ReworkedQuantity { get; set; }
    public ProductionOrderStatus Status { get; set; }
    public Guid? SalesOrderId { get; set; }
    public string? SalesOrderNumber { get; set; }
    public Guid? ParentProductionOrderId { get; set; }
    public string? Description { get; set; }
    public DateTime? PlannedStart { get; set; }
    public DateTime? PlannedEnd { get; set; }
    public int EstimatedDurationMinutes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public Guid? NextOperationId { get; set; }
    public int CompletedOperationCount { get; set; }
    public List<ProductionOrderLineDto> Lines { get; set; } = new();
    public List<ProductionOrderOperationDto> Operations { get; set; } = new();
    public List<ProductionOrderConfirmationDto> Confirmations { get; set; } = new();
}

public class CreateProductionOrderDto
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public Guid? WarehouseId { get; set; }
    public Guid? SalesOrderId { get; set; }
    public string? Description { get; set; }
    public DateTime? PlannedStart { get; set; }
    public DateTime? PlannedEnd { get; set; }
}

public class CompleteProductionOperationDto
{
    /// <summary>İyi ürün miktarı (0 olabilir; fire/rework ile birlikte en az biri &gt; 0).</summary>
    public int Quantity { get; set; }
    public int ScrapQuantity { get; set; }
    public string? ScrapReason { get; set; }
    public int ReworkQuantity { get; set; }
    public string? ReworkReason { get; set; }

    /// <summary>Son operasyonda mamül lot takibi açıksa SKT zorunlu.</summary>
    public DateTime? FinishedLotExpiryDate { get; set; }

    /// <summary>Boşsa otomatik lot no üretilir (OrderNumber-yyyyMMddHHmmss).</summary>
    public string? FinishedLotNumber { get; set; }
}

public class ScrapProductionOperationDto
{
    public int ScrapQuantity { get; set; }
    public string ScrapReason { get; set; } = string.Empty;
}

public class ReworkProductionOperationDto
{
    public int ReworkQuantity { get; set; }
    public string ReworkReason { get; set; } = string.Empty;
}

public class SplitProductionOrderDto
{
    public int Quantity { get; set; }
}

public class ShopFloorQueueItemDto
{
    public Guid ProductionOrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductSku { get; set; } = string.Empty;
    public Guid OperationId { get; set; }
    public Guid ProductionOrderOperationId { get; set; }
    public string OperationName { get; set; } = string.Empty;
    public Guid? WorkCenterId { get; set; }
    public string? WorkCenterCode { get; set; }
    public string? WorkCenterName { get; set; }
    public int Sequence { get; set; }
    public int DurationMinutes { get; set; }
    public int OrderQuantity { get; set; }
    public int CompletedQuantity { get; set; }
    public int MaxCompletableQuantity { get; set; }
    public int MaxScrapableQuantity { get; set; }
    public int MaxReworkableQuantity { get; set; }
    public int InWipQuantity { get; set; }
    public DateTime? PlannedStart { get; set; }
    public DateTime? PlannedEnd { get; set; }
}

public class WorkCenterLoadDto
{
    public Guid WorkCenterId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal? CapacityPerHour { get; set; }
    public int RemainingMinutes { get; set; }
    public decimal? LoadRatio { get; set; }
    public int OpenOperationCount { get; set; }
}
