using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.SalesOrder;

public class SalesOrderLineDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}

public class SalesOrderDto
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public SalesOrderStatus Status { get; set; }
    public string? Description { get; set; }
    public Guid? FulfilledInvoiceId { get; set; }
    public string? FulfilledInvoiceNumber { get; set; }
    public List<SalesOrderLineDto> Lines { get; set; } = new();
}

public class UpsertSalesOrderLineDto
{
    public Guid ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class CreateSalesOrderDto
{
    public Guid CustomerId { get; set; }
    public DateTime? OrderDate { get; set; }
    public string? Description { get; set; }
    public List<UpsertSalesOrderLineDto> Lines { get; set; } = new();
}

public class UpdateSalesOrderDto
{
    public Guid CustomerId { get; set; }
    public DateTime OrderDate { get; set; }
    public string? Description { get; set; }
    public List<UpsertSalesOrderLineDto> Lines { get; set; } = new();
}

public enum SuggestedStockAction
{
    None = 0,
    Purchase = 1,
    Produce = 2,
    PurchaseOrProduce = 3
}

public class SalesOrderAvailabilityLineDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int OrderedQty { get; set; }
    public int CurrentStock { get; set; }
    public int ShortageQty { get; set; }
    public bool CanProduce { get; set; }
    public SuggestedStockAction SuggestedAction { get; set; }
}

public class SalesOrderAvailabilityDto
{
    public Guid SalesOrderId { get; set; }
    public List<SalesOrderAvailabilityLineDto> Lines { get; set; } = new();
}
