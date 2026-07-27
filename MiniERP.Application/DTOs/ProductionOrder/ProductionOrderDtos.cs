using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.ProductionOrder;

public class ProductionOrderLineDto
{
    public Guid Id { get; set; }
    public Guid ComponentProductId { get; set; }
    public string ComponentProductName { get; set; } = string.Empty;
    public decimal QuantityPerUnit { get; set; }
    public int RequiredQuantity { get; set; }
    public int? CurrentStock { get; set; }
}

public class ProductionOrderOperationDto
{
    public Guid Id { get; set; }
    public Guid OperationId { get; set; }
    public string OperationName { get; set; } = string.Empty;
    public int Sequence { get; set; }
    public int DurationMinutes { get; set; }
    public int CompletedQuantity { get; set; }
    /// <summary>Bu adımda daha bildirilebilecek azami miktar (önceki adım / emir tavanı).</summary>
    public int MaxCompletableQuantity { get; set; }
    public ProductionOrderOperationStatus Status { get; set; }
    public DateTime? CompletedAt { get; set; }
}

public class ProductionOrderDto
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string ProductSku { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public ProductionOrderStatus Status { get; set; }
    public Guid? SalesOrderId { get; set; }
    public string? SalesOrderNumber { get; set; }
    public string? Description { get; set; }
    public int EstimatedDurationMinutes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public Guid? NextOperationId { get; set; }
    public int CompletedOperationCount { get; set; }
    public List<ProductionOrderLineDto> Lines { get; set; } = new();
    public List<ProductionOrderOperationDto> Operations { get; set; } = new();
}

public class CreateProductionOrderDto
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public Guid? SalesOrderId { get; set; }
    public string? Description { get; set; }
}

public class CompleteProductionOperationDto
{
    public int Quantity { get; set; }
}
