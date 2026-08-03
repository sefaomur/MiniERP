using MiniERP.Domain.Enums;

namespace MiniERP.Application.DTOs.Dashboard;

/// <summary>Rol ayırıcılı operasyonel dashboard. Yalnızca JWT rolüne karşılık gelen alt nesne dolu gelir.</summary>
public class RoleDashboardDto
{
    public string Role { get; set; } = string.Empty;
    public AdminDashboardDto? Admin { get; set; }
    public SalesDashboardDto? Sales { get; set; }
    public PurchasingDashboardDto? Purchasing { get; set; }
    public ProductionDashboardDto? Production { get; set; }
    public AccountingDashboardDto? Accounting { get; set; }
    public WarehouseDashboardDto? Warehouse { get; set; }
}

public class AdminDashboardDto
{
    public int PendingWarehouseCount { get; set; }
    public int OpenSalesOrderCount { get; set; }
    public int OpenPurchaseOrderCount { get; set; }
    public int ActiveProductionOrderCount { get; set; }
    public int OpenReceivableCount { get; set; }
    public int OpenPayableCount { get; set; }
    public decimal TotalReceivables { get; set; }
    public decimal TotalPayables { get; set; }
    public decimal TotalStockValue { get; set; }
    public decimal WeeklySalesTotal { get; set; }
    public List<DashboardInvoiceQueueItemDto> PendingWarehouse { get; set; } = new();
    public List<DashboardCriticalStockItemDto> CriticalStock { get; set; } = new();
    public List<DashboardAuditItemDto> RecentAudit { get; set; } = new();
}

public class SalesDashboardDto
{
    public int ConfirmedOrderCount { get; set; }
    public int DraftOrderCount { get; set; }
    public int ShortageAlertCount { get; set; }
    public int OpenReceivableCount { get; set; }
    public decimal TotalReceivables { get; set; }
    public decimal WeeklySalesTotal { get; set; }
    public List<DashboardOrderQueueItemDto> ConfirmedOrders { get; set; } = new();
    public List<DashboardOrderQueueItemDto> DraftOrders { get; set; } = new();
    public List<DashboardShortageItemDto> Shortages { get; set; } = new();
    public List<DashboardInvoiceQueueItemDto> OpenReceivables { get; set; } = new();
    public List<WeeklySalesDto> WeeklySales { get; set; } = new();
}

public class PurchasingDashboardDto
{
    public int OpenPurchaseOrderCount { get; set; }
    public int PartialReceiptCount { get; set; }
    public int PurchaseSuggestionCount { get; set; }
    public int PendingInboundCount { get; set; }
    public int OpenPayableCount { get; set; }
    public decimal TotalPayables { get; set; }
    public List<DashboardPurchaseOrderQueueItemDto> OpenPurchaseOrders { get; set; } = new();
    public List<DashboardPurchaseOrderQueueItemDto> PartialReceipts { get; set; } = new();
    public List<DashboardSuggestionItemDto> PurchaseSuggestions { get; set; } = new();
    public List<DashboardInvoiceQueueItemDto> PendingInbound { get; set; } = new();
    public List<DashboardInvoiceQueueItemDto> OpenPayables { get; set; } = new();
}

public class ProductionDashboardDto
{
    public int ActiveOrderCount { get; set; }
    public int DraftOrderCount { get; set; }
    public int BlockedOrderCount { get; set; }
    public int ProduceSuggestionCount { get; set; }
    public int CompletedThisWeekCount { get; set; }
    public int CompletedThisWeekQty { get; set; }
    public List<DashboardProductionOrderQueueItemDto> ShopFloor { get; set; } = new();
    public List<DashboardProductionOrderQueueItemDto> DraftOrders { get; set; } = new();
    public List<DashboardProductionShortageItemDto> ComponentShortages { get; set; } = new();
    public List<DashboardSuggestionItemDto> ProduceSuggestions { get; set; } = new();
}

public class AccountingDashboardDto
{
    public decimal TotalReceivables { get; set; }
    public int OpenReceivableCount { get; set; }
    public decimal TotalPayables { get; set; }
    public int OpenPayableCount { get; set; }
    public int UnallocatedPaymentCount { get; set; }
    public decimal MonthRevenue { get; set; }
    public decimal MonthCost { get; set; }
    public decimal MonthMargin { get; set; }
    public decimal MonthMarginPercent { get; set; }
    public List<DashboardInvoiceQueueItemDto> OldestOpenInvoices { get; set; } = new();
    public List<DashboardPaymentQueueItemDto> UnallocatedPayments { get; set; } = new();
    public List<DashboardBalanceItemDto> TopBalances { get; set; } = new();
}

public class WarehouseDashboardDto
{
    public int PendingApprovalCount { get; set; }
    public int PurchasePendingCount { get; set; }
    public int SalesPendingCount { get; set; }
    public int DraftTransferCount { get; set; }
    public int CriticalStockCount { get; set; }
    public List<DashboardInvoiceQueueItemDto> PendingApprovals { get; set; } = new();
    public List<DashboardTransferQueueItemDto> DraftTransfers { get; set; } = new();
    public List<DashboardCriticalStockItemDto> CriticalStock { get; set; } = new();
    public List<DashboardMovementItemDto> RecentMovements { get; set; } = new();
}

public class DashboardOrderQueueItemDto
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public int LineCount { get; set; }
    public SalesOrderStatus Status { get; set; }
}

public class DashboardPurchaseOrderQueueItemDto
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string SupplierName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public PurchaseOrderStatus Status { get; set; }
    public int RemainingQtySum { get; set; }
    public string? LastReceivedInvoiceNumber { get; set; }
}

public class DashboardProductionOrderQueueItemDto
{
    public Guid Id { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public ProductionOrderStatus Status { get; set; }
    public string? NextOperationName { get; set; }
    public int CompletedOperationCount { get; set; }
    public int TotalOperationCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class DashboardInvoiceQueueItemDto
{
    public Guid Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public InvoiceType Type { get; set; }
    public DocumentKind DocumentKind { get; set; }
    public InvoiceStatus Status { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public decimal GrandTotal { get; set; }
    public decimal RemainingAmount { get; set; }
    public DateTime IssueDate { get; set; }
    public int LineCount { get; set; }
    public int AgeDays { get; set; }
}

public class DashboardCriticalStockItemDto
{
    public Guid ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int CurrentStock { get; set; }
    public int CriticalStockLevel { get; set; }
    public int Shortage { get; set; }
}

public class DashboardShortageItemDto
{
    public Guid? SalesOrderId { get; set; }
    public string? SalesOrderNumber { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int ShortageQty { get; set; }
    public string SuggestedAction { get; set; } = string.Empty;
}

public class DashboardSuggestionItemDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int AvailableQty { get; set; }
    public string? SalesOrderNumber { get; set; }
    public string Action { get; set; } = string.Empty;
}

public class DashboardProductionShortageItemDto
{
    public Guid OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string ComponentName { get; set; } = string.Empty;
    public int RequiredQty { get; set; }
    public int CurrentStock { get; set; }
}

public class DashboardPaymentQueueItemDto
{
    public Guid Id { get; set; }
    public string PaymentNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public PaymentDirection Direction { get; set; }
    public decimal UnallocatedAmount { get; set; }
    public DateTime PaymentDate { get; set; }
}

public class DashboardBalanceItemDto
{
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public CustomerType CustomerType { get; set; }
    public decimal Balance { get; set; }
    public int OpenInvoiceCount { get; set; }
}

public class DashboardTransferQueueItemDto
{
    public Guid Id { get; set; }
    public string TransferNumber { get; set; } = string.Empty;
    public string FromWarehouseName { get; set; } = string.Empty;
    public string ToWarehouseName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class DashboardMovementItemDto
{
    public Guid Id { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public StockMovementType Type { get; set; }
    public StockMovementCategory Category { get; set; }
    public int Quantity { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class DashboardAuditItemDto
{
    public Guid Id { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityNumber { get; set; }
    public string Summary { get; set; } = string.Empty;
    public string? UserEmail { get; set; }
    public DateTime CreatedAt { get; set; }
}
