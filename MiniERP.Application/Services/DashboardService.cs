using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Dashboard;
using MiniERP.Application.DTOs.Planning;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class DashboardService : IDashboardService
{
    private const int QueueTake = 8;

    private readonly IProductRepository _productRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IStockMovementRepository _stockMovementRepository;
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly IProductStockRepository _stockRepository;
    private readonly ISalesOrderRepository _salesOrderRepository;
    private readonly IPurchaseOrderRepository _purchaseOrderRepository;
    private readonly IProductionOrderRepository _productionOrderRepository;
    private readonly IStockTransferRepository _stockTransferRepository;
    private readonly IPaymentRepository _paymentRepository;
    private readonly ICurrentUserService _currentUser;
    private readonly IPlanningService _planningService;
    private readonly IPaymentService _paymentService;
    private readonly IReportService _reportService;
    private readonly IAuditService _auditService;

    public DashboardService(
        IProductRepository productRepository,
        ICustomerRepository customerRepository,
        IStockMovementRepository stockMovementRepository,
        IInvoiceRepository invoiceRepository,
        IProductStockRepository stockRepository,
        ISalesOrderRepository salesOrderRepository,
        IPurchaseOrderRepository purchaseOrderRepository,
        IProductionOrderRepository productionOrderRepository,
        IStockTransferRepository stockTransferRepository,
        IPaymentRepository paymentRepository,
        ICurrentUserService currentUser,
        IPlanningService planningService,
        IPaymentService paymentService,
        IReportService reportService,
        IAuditService auditService)
    {
        _productRepository = productRepository;
        _customerRepository = customerRepository;
        _stockMovementRepository = stockMovementRepository;
        _invoiceRepository = invoiceRepository;
        _stockRepository = stockRepository;
        _salesOrderRepository = salesOrderRepository;
        _purchaseOrderRepository = purchaseOrderRepository;
        _productionOrderRepository = productionOrderRepository;
        _stockTransferRepository = stockTransferRepository;
        _paymentRepository = paymentRepository;
        _currentUser = currentUser;
        _planningService = planningService;
        _paymentService = paymentService;
        _reportService = reportService;
        _auditService = auditService;
    }

    public async Task<RoleDashboardDto> GetForCurrentUserAsync()
    {
        var role = _currentUser.Role;
        if (!RoleNames.IsValid(role))
            throw new UnauthorizedAppException("Dashboard için geçerli bir kullanıcı rolü bulunamadı.");

        return role switch
        {
            RoleNames.Admin => new RoleDashboardDto { Role = role, Admin = await BuildAdminAsync() },
            RoleNames.Sales => new RoleDashboardDto { Role = role, Sales = await BuildSalesAsync() },
            RoleNames.Purchasing => new RoleDashboardDto { Role = role, Purchasing = await BuildPurchasingAsync() },
            RoleNames.Production => new RoleDashboardDto { Role = role, Production = await BuildProductionAsync() },
            RoleNames.Accounting => new RoleDashboardDto { Role = role, Accounting = await BuildAccountingAsync() },
            RoleNames.Warehouse => new RoleDashboardDto { Role = role, Warehouse = await BuildWarehouseAsync() },
            _ => throw new UnauthorizedAppException("Bu rol için dashboard tanımlı değil.")
        };
    }

    public async Task<DashboardKpiDto> GetKpisAsync()
    {
        var products = await _productRepository.GetAllAsync();
        var customers = await _customerRepository.GetAllAsync();
        var allProducts = products.ToList();
        var balances = await _stockRepository.GetAllAsync();
        var totalStockValue = balances.Sum(s => s.Quantity * s.AverageCost);
        var priceById = allProducts.ToDictionary(p => p.Id, p => p.Price);
        var totalStockSalesValue = balances.Sum(s =>
            s.Quantity * (priceById.TryGetValue(s.ProductId, out var price) ? price : 0m));

        var (receivables, payables) = await GetOpenReceivablesAndPayablesAsync();

        return new DashboardKpiDto
        {
            TotalProducts = allProducts.Count(p => p.ParentProductId == null),
            TotalStockValue = totalStockValue,
            TotalStockSalesValue = totalStockSalesValue,
            TotalCustomers = customers.Count(c => CustomerRolePolicy.CanBuy(c.Type)),
            TotalSuppliers = customers.Count(c => CustomerRolePolicy.CanSupply(c.Type)),
            TotalReceivables = receivables.Sum(i => i.RemainingAmount),
            TotalPayables = payables.Sum(i => i.RemainingAmount),
            OpenReceivableCount = receivables.Count,
            OpenPayableCount = payables.Count
        };
    }

    public async Task<IEnumerable<WeeklySalesDto>> GetWeeklySalesAsync()
    {
        var movements = await _stockMovementRepository.GetAllAsync();
        return BuildWeeklySales(movements);
    }

    private async Task<AdminDashboardDto> BuildAdminAsync()
    {
        var invoices = (await _invoiceRepository.GetAllAsync()).ToList();
        var salesOrders = await _salesOrderRepository.GetAllAsync();
        var purchaseOrders = await _purchaseOrderRepository.GetAllAsync();
        var productionOrders = await _productionOrderRepository.GetAllAsync();
        var products = (await _productRepository.GetAllAsync()).ToList();
        var balances = await _stockRepository.GetAllAsync();
        var weekly = BuildWeeklySales(await _stockMovementRepository.GetAllAsync()).ToList();
        var audit = await _auditService.GetRecentAsync(QueueTake);

        var pendingWarehouse = invoices
            .Where(i => i.Status == InvoiceStatus.PendingWarehouse)
            .OrderBy(i => i.IssueDate)
            .ToList();

        var (receivables, payables) = SplitOpenInvoices(invoices);

        return new AdminDashboardDto
        {
            PendingWarehouseCount = pendingWarehouse.Count,
            OpenSalesOrderCount = salesOrders.Count(o =>
                o.Status is SalesOrderStatus.Confirmed or SalesOrderStatus.PartiallyFulfilled),
            OpenPurchaseOrderCount = purchaseOrders.Count(o =>
                o.Status is PurchaseOrderStatus.Confirmed or PurchaseOrderStatus.PartiallyReceived),
            ActiveProductionOrderCount = productionOrders.Count(o =>
                o.Status is ProductionOrderStatus.Released or ProductionOrderStatus.InProgress),
            OpenReceivableCount = receivables.Count,
            OpenPayableCount = payables.Count,
            TotalReceivables = receivables.Sum(i => i.RemainingAmount),
            TotalPayables = payables.Sum(i => i.RemainingAmount),
            TotalStockValue = balances.Sum(s => s.Quantity * s.AverageCost),
            WeeklySalesTotal = weekly.Sum(d => d.Total),
            PendingWarehouse = pendingWarehouse.Take(QueueTake).Select(MapInvoiceQueueItem).ToList(),
            CriticalStock = BuildCriticalStock(products).Take(QueueTake).ToList(),
            RecentAudit = audit.Select(a => new DashboardAuditItemDto
            {
                Id = a.Id,
                Action = a.Action,
                EntityType = a.EntityType,
                EntityNumber = a.EntityNumber,
                Summary = a.Summary,
                UserEmail = a.UserEmail,
                CreatedAt = a.CreatedAt
            }).ToList()
        };
    }

    private async Task<SalesDashboardDto> BuildSalesAsync()
    {
        var orders = await _salesOrderRepository.GetAllAsync();
        var confirmed = orders
            .Where(o => o.Status is SalesOrderStatus.Confirmed or SalesOrderStatus.PartiallyFulfilled)
            .OrderByDescending(o => o.OrderDate)
            .ToList();
        var drafts = orders
            .Where(o => o.Status == SalesOrderStatus.Draft)
            .OrderByDescending(o => o.OrderDate)
            .ToList();

        var invoices = (await _invoiceRepository.GetAllAsync()).ToList();
        var (receivables, _) = SplitOpenInvoices(invoices);
        var weekly = BuildWeeklySales(await _stockMovementRepository.GetAllAsync()).ToList();

        var planning = await _planningService.GetSuggestionsAsync();
        var shortages = planning.Suggestions
            .OrderByDescending(s => s.Quantity)
            .Take(QueueTake)
            .Select(s => new DashboardShortageItemDto
            {
                SalesOrderId = s.SalesOrderId,
                SalesOrderNumber = s.SalesOrderNumber,
                ProductId = s.ProductId,
                ProductName = s.ProductName,
                Sku = s.Sku,
                ShortageQty = s.Quantity,
                SuggestedAction = s.Action == PlanningAction.Produce ? "Üret" : "Satın al"
            })
            .ToList();

        return new SalesDashboardDto
        {
            ConfirmedOrderCount = confirmed.Count,
            DraftOrderCount = drafts.Count,
            ShortageAlertCount = planning.Suggestions.Count,
            OpenReceivableCount = receivables.Count,
            TotalReceivables = receivables.Sum(i => i.RemainingAmount),
            WeeklySalesTotal = weekly.Sum(d => d.Total),
            ConfirmedOrders = confirmed.Take(QueueTake).Select(MapSalesOrder).ToList(),
            DraftOrders = drafts.Take(QueueTake).Select(MapSalesOrder).ToList(),
            Shortages = shortages,
            OpenReceivables = receivables
                .OrderByDescending(i => i.RemainingAmount)
                .Take(QueueTake)
                .Select(MapInvoiceQueueItem)
                .ToList(),
            WeeklySales = weekly
        };
    }

    private async Task<PurchasingDashboardDto> BuildPurchasingAsync()
    {
        var orders = await _purchaseOrderRepository.GetAllAsync();
        var open = orders
            .Where(o => o.Status is PurchaseOrderStatus.Confirmed or PurchaseOrderStatus.PartiallyReceived)
            .OrderByDescending(o => o.OrderDate)
            .ToList();
        var partial = orders
            .Where(o => o.Status == PurchaseOrderStatus.PartiallyReceived)
            .OrderByDescending(o => o.OrderDate)
            .ToList();

        var invoices = (await _invoiceRepository.GetAllAsync()).ToList();
        var (_, payables) = SplitOpenInvoices(invoices);
        var pendingInbound = invoices
            .Where(i =>
                i.Status == InvoiceStatus.PendingWarehouse &&
                i.Type == InvoiceType.Purchase)
            .OrderBy(i => i.IssueDate)
            .ToList();

        var planning = await _planningService.GetSuggestionsAsync();
        var purchaseSuggestions = planning.Suggestions
            .Where(s => s.Action == PlanningAction.Purchase)
            .OrderByDescending(s => s.Quantity)
            .Take(QueueTake)
            .Select(MapSuggestion)
            .ToList();

        return new PurchasingDashboardDto
        {
            OpenPurchaseOrderCount = open.Count,
            PartialReceiptCount = partial.Count,
            PurchaseSuggestionCount = planning.Suggestions.Count(s => s.Action == PlanningAction.Purchase),
            PendingInboundCount = pendingInbound.Count,
            OpenPayableCount = payables.Count,
            TotalPayables = payables.Sum(i => i.RemainingAmount),
            OpenPurchaseOrders = open.Take(QueueTake).Select(MapPurchaseOrder).ToList(),
            PartialReceipts = partial.Take(QueueTake).Select(MapPurchaseOrder).ToList(),
            PurchaseSuggestions = purchaseSuggestions,
            PendingInbound = pendingInbound.Take(QueueTake).Select(MapInvoiceQueueItem).ToList(),
            OpenPayables = payables
                .OrderByDescending(i => i.RemainingAmount)
                .Take(QueueTake)
                .Select(MapInvoiceQueueItem)
                .ToList()
        };
    }

    private async Task<ProductionDashboardDto> BuildProductionAsync()
    {
        var orders = await _productionOrderRepository.GetAllAsync();
        var shopFloor = orders
            .Where(o => o.Status is ProductionOrderStatus.Released or ProductionOrderStatus.InProgress)
            .OrderByDescending(o => o.CreatedAt)
            .ToList();
        var drafts = orders
            .Where(o => o.Status == ProductionOrderStatus.Draft)
            .OrderByDescending(o => o.CreatedAt)
            .ToList();

        var weekAgo = DateTime.UtcNow.Date.AddDays(-6);
        var completedWeek = orders
            .Where(o =>
                o.Status == ProductionOrderStatus.Completed &&
                o.CompletedAt.HasValue &&
                o.CompletedAt.Value.Date >= weekAgo)
            .ToList();

        var componentShortages = shopFloor
            .SelectMany(o => o.Lines.Select(l => new { Order = o, Line = l }))
            .Select(x => new DashboardProductionShortageItemDto
            {
                OrderId = x.Order.Id,
                OrderNumber = x.Order.OrderNumber,
                ComponentName = x.Line.ComponentProductName,
                RequiredQty = x.Line.RequiredQuantity,
                CurrentStock = x.Line.ComponentProduct?.CurrentStock ?? 0
            })
            .Where(x => x.CurrentStock < x.RequiredQty)
            .OrderByDescending(x => x.RequiredQty - x.CurrentStock)
            .Take(QueueTake)
            .ToList();

        var blockedIds = componentShortages.Select(x => x.OrderId).Distinct().Count();

        var planning = await _planningService.GetSuggestionsAsync();
        var produceSuggestions = planning.Suggestions
            .Where(s => s.Action == PlanningAction.Produce)
            .OrderByDescending(s => s.Quantity)
            .Take(QueueTake)
            .Select(MapSuggestion)
            .ToList();

        return new ProductionDashboardDto
        {
            ActiveOrderCount = shopFloor.Count,
            DraftOrderCount = drafts.Count,
            BlockedOrderCount = blockedIds,
            ProduceSuggestionCount = planning.Suggestions.Count(s => s.Action == PlanningAction.Produce),
            CompletedThisWeekCount = completedWeek.Count,
            CompletedThisWeekQty = completedWeek.Sum(o => o.Quantity),
            ShopFloor = shopFloor.Take(QueueTake).Select(MapProductionOrder).ToList(),
            DraftOrders = drafts.Take(QueueTake).Select(MapProductionOrder).ToList(),
            ComponentShortages = componentShortages,
            ProduceSuggestions = produceSuggestions
        };
    }

    private async Task<AccountingDashboardDto> BuildAccountingAsync()
    {
        var invoices = (await _invoiceRepository.GetAllAsync()).ToList();
        var (receivables, payables) = SplitOpenInvoices(invoices);
        var openAll = receivables.Concat(payables)
            .OrderBy(i => i.IssueDate)
            .Take(QueueTake)
            .Select(MapInvoiceQueueItem)
            .ToList();

        var payments = await _paymentRepository.GetAllAsync();
        var unallocated = payments
            .Where(p => p.UnallocatedAmount > 0)
            .OrderByDescending(p => p.UnallocatedAmount)
            .ToList();

        var balances = await _paymentService.GetBalancesAsync();
        var topBalances = balances
            .OrderByDescending(b => Math.Abs(b.Balance))
            .Take(QueueTake)
            .Select(b => new DashboardBalanceItemDto
            {
                CustomerId = b.CustomerId,
                CustomerName = b.CustomerName,
                CustomerType = b.CustomerType,
                Balance = b.Balance,
                OpenInvoiceCount = b.OpenInvoiceCount
            })
            .ToList();

        var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var profitability = await _reportService.GetProfitabilityAsync(monthStart, DateTime.UtcNow);

        return new AccountingDashboardDto
        {
            TotalReceivables = receivables.Sum(i => i.RemainingAmount),
            OpenReceivableCount = receivables.Count,
            TotalPayables = payables.Sum(i => i.RemainingAmount),
            OpenPayableCount = payables.Count,
            UnallocatedPaymentCount = unallocated.Count,
            MonthRevenue = profitability.TotalRevenue,
            MonthCost = profitability.TotalCost,
            MonthMargin = profitability.TotalMargin,
            MonthMarginPercent = profitability.MarginPercent,
            OldestOpenInvoices = openAll,
            UnallocatedPayments = unallocated.Take(QueueTake).Select(p => new DashboardPaymentQueueItemDto
            {
                Id = p.Id,
                PaymentNumber = p.PaymentNumber,
                CustomerName = p.Customer?.Name ?? string.Empty,
                Direction = p.Direction,
                UnallocatedAmount = p.UnallocatedAmount,
                PaymentDate = p.PaymentDate
            }).ToList(),
            TopBalances = topBalances
        };
    }

    private async Task<WarehouseDashboardDto> BuildWarehouseAsync()
    {
        var invoices = (await _invoiceRepository.GetAllAsync()).ToList();
        var pending = invoices
            .Where(i => i.Status == InvoiceStatus.PendingWarehouse)
            .OrderBy(i => i.IssueDate)
            .ToList();
        var purchasePending = pending.Where(i => i.Type == InvoiceType.Purchase).ToList();
        var salesPending = pending.Where(i => i.Type == InvoiceType.Sales).ToList();

        var transfers = await _stockTransferRepository.GetAllAsync();
        var draftTransfers = transfers
            .Where(t => t.Status == StockTransferStatus.Draft)
            .OrderByDescending(t => t.CreatedAt)
            .ToList();

        var products = (await _productRepository.GetAllAsync()).ToList();
        var critical = BuildCriticalStock(products).ToList();

        var movements = (await _stockMovementRepository.GetAllAsync())
            .OrderByDescending(m => m.CreatedAt)
            .Take(QueueTake)
            .Select(m => new DashboardMovementItemDto
            {
                Id = m.Id,
                ProductName = m.Product?.Name ?? string.Empty,
                Type = m.Type,
                Category = m.Category,
                Quantity = m.Quantity,
                WarehouseName = m.Warehouse?.Name ?? string.Empty,
                CreatedAt = m.CreatedAt
            })
            .ToList();

        return new WarehouseDashboardDto
        {
            PendingApprovalCount = pending.Count,
            PurchasePendingCount = purchasePending.Count,
            SalesPendingCount = salesPending.Count,
            DraftTransferCount = draftTransfers.Count,
            CriticalStockCount = critical.Count,
            PendingApprovals = pending.Take(QueueTake).Select(MapInvoiceQueueItem).ToList(),
            DraftTransfers = draftTransfers.Take(QueueTake).Select(t => new DashboardTransferQueueItemDto
            {
                Id = t.Id,
                TransferNumber = t.TransferNumber,
                FromWarehouseName = t.FromWarehouse?.Name ?? string.Empty,
                ToWarehouseName = t.ToWarehouse?.Name ?? string.Empty,
                CreatedAt = t.CreatedAt
            }).ToList(),
            CriticalStock = critical.Take(QueueTake).ToList(),
            RecentMovements = movements
        };
    }

    private async Task<(List<Invoice> Receivables, List<Invoice> Payables)> GetOpenReceivablesAndPayablesAsync()
    {
        var invoices = (await _invoiceRepository.GetAllAsync()).ToList();
        return SplitOpenInvoices(invoices);
    }

    private static (List<Invoice> Receivables, List<Invoice> Payables) SplitOpenInvoices(IEnumerable<Invoice> invoices)
    {
        var open = invoices
            .Where(i =>
                i.DocumentKind == DocumentKind.Invoice &&
                i.Status != InvoiceStatus.Draft &&
                i.Status != InvoiceStatus.PendingWarehouse &&
                i.Status != InvoiceStatus.Cancelled &&
                i.Status != InvoiceStatus.Rejected &&
                i.RemainingAmount > 0)
            .ToList();

        return (
            open.Where(i => i.Type == InvoiceType.Sales).ToList(),
            open.Where(i => i.Type == InvoiceType.Purchase).ToList());
    }

    private static List<WeeklySalesDto> BuildWeeklySales(IEnumerable<StockMovement> movements)
    {
        var dayNames = new[] { "Paz", "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt" };
        var lastDay = DateTime.UtcNow.Date;
        var firstDay = lastDay.AddDays(-6);

        // İptal/iade ters kayıtları günün cirosundan düşülür.
        var totalsByDate = movements
            .Where(m =>
                ((m.Category == StockMovementCategory.Sales && m.Type == StockMovementType.Issue) ||
                 (m.Category == StockMovementCategory.SalesReturn && m.Type == StockMovementType.Entry)) &&
                m.CreatedAt.Date >= firstDay &&
                m.CreatedAt.Date <= lastDay)
            .GroupBy(m => m.CreatedAt.Date)
            .ToDictionary(
                g => g.Key,
                g => g.Sum(m => (m.Category == StockMovementCategory.SalesReturn ? -m.Quantity : m.Quantity) * m.UnitPrice));

        return Enumerable.Range(0, 7)
            .Select(offset =>
            {
                var date = firstDay.AddDays(offset);
                return new WeeklySalesDto
                {
                    Day = dayNames[(int)date.DayOfWeek],
                    Total = totalsByDate.TryGetValue(date, out var total) ? total : 0m
                };
            })
            .ToList();
    }

    private static List<DashboardCriticalStockItemDto> BuildCriticalStock(IEnumerable<Product> products) =>
        products
            .Where(p => p.CriticalStockLevel > 0 && p.CurrentStock <= p.CriticalStockLevel)
            .OrderBy(p => p.CurrentStock - p.CriticalStockLevel)
            .Select(p => new DashboardCriticalStockItemDto
            {
                ProductId = p.Id,
                Name = p.Name,
                Sku = p.Sku,
                CurrentStock = p.CurrentStock,
                CriticalStockLevel = p.CriticalStockLevel,
                Shortage = Math.Max(0, p.CriticalStockLevel - p.CurrentStock)
            })
            .ToList();

    private static DashboardOrderQueueItemDto MapSalesOrder(SalesOrder o) => new()
    {
        Id = o.Id,
        OrderNumber = o.OrderNumber,
        CustomerName = o.Customer?.Name ?? string.Empty,
        OrderDate = o.OrderDate,
        LineCount = o.Lines?.Count ?? 0,
        Status = o.Status
    };

    private static DashboardPurchaseOrderQueueItemDto MapPurchaseOrder(PurchaseOrder o) => new()
    {
        Id = o.Id,
        OrderNumber = o.OrderNumber,
        SupplierName = o.Supplier?.Name ?? string.Empty,
        OrderDate = o.OrderDate,
        Status = o.Status,
        RemainingQtySum = o.Lines?.Sum(l => l.RemainingQuantity) ?? 0,
        LastReceivedInvoiceNumber = o.LastReceivedInvoice?.InvoiceNumber
    };

    private static DashboardProductionOrderQueueItemDto MapProductionOrder(ProductionOrder o)
    {
        var ops = o.Operations?.OrderBy(x => x.Sequence).ToList() ?? [];
        var next = ops.FirstOrDefault(x =>
            x.Status is ProductionOrderOperationStatus.Pending or ProductionOrderOperationStatus.InProgress);

        return new DashboardProductionOrderQueueItemDto
        {
            Id = o.Id,
            OrderNumber = o.OrderNumber,
            ProductName = o.Product?.Name ?? string.Empty,
            Quantity = o.Quantity,
            Status = o.Status,
            NextOperationName = next?.OperationName,
            CompletedOperationCount = ops.Count(x => x.Status == ProductionOrderOperationStatus.Completed),
            TotalOperationCount = ops.Count,
            CreatedAt = o.CreatedAt
        };
    }

    private static DashboardInvoiceQueueItemDto MapInvoiceQueueItem(Invoice i) => new()
    {
        Id = i.Id,
        InvoiceNumber = i.InvoiceNumber,
        Type = i.Type,
        DocumentKind = i.DocumentKind,
        Status = i.Status,
        CustomerName = i.Customer?.Name ?? string.Empty,
        GrandTotal = i.GrandTotal,
        RemainingAmount = i.RemainingAmount,
        IssueDate = i.IssueDate,
        LineCount = i.Lines?.Count ?? 0,
        AgeDays = Math.Max(0, (DateTime.UtcNow.Date - i.IssueDate.Date).Days)
    };

    private static DashboardSuggestionItemDto MapSuggestion(PlanningSuggestionDto s) => new()
    {
        ProductId = s.ProductId,
        ProductName = s.ProductName,
        Sku = s.Sku,
        Quantity = s.Quantity,
        AvailableQty = s.AvailableQty,
        SalesOrderNumber = s.SalesOrderNumber,
        Action = s.Action.ToString()
    };
}
