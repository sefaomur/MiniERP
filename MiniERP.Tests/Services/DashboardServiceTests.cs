using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Audit;
using MiniERP.Application.DTOs.Payment;
using MiniERP.Application.DTOs.Planning;
using MiniERP.Application.DTOs.Report;
using MiniERP.Application.Services;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class DashboardServiceTests
{
    private readonly Mock<IProductRepository> _productRepo = new();
    private readonly Mock<ICustomerRepository> _customerRepo = new();
    private readonly Mock<IStockMovementRepository> _movementRepo = new();
    private readonly Mock<IInvoiceRepository> _invoiceRepo = new();
    private readonly Mock<IProductStockRepository> _stockRepo = new();
    private readonly Mock<ISalesOrderRepository> _salesOrderRepo = new();
    private readonly Mock<IPurchaseOrderRepository> _purchaseOrderRepo = new();
    private readonly Mock<IProductionOrderRepository> _productionOrderRepo = new();
    private readonly Mock<IStockTransferRepository> _stockTransferRepo = new();
    private readonly Mock<IPaymentRepository> _paymentRepo = new();
    private readonly Mock<ICurrentUserService> _currentUser = new();
    private readonly Mock<IPlanningService> _planning = new();
    private readonly Mock<IPaymentService> _paymentService = new();
    private readonly Mock<IReportService> _reportService = new();
    private readonly Mock<IAuditService> _auditService = new();

    private DashboardService CreateService()
    {
        _customerRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Customer>());
        _invoiceRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Invoice>());
        _stockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<ProductStock>());
        _salesOrderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<SalesOrder>());
        _purchaseOrderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<PurchaseOrder>());
        _productionOrderRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<ProductionOrder>());
        _stockTransferRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<StockTransfer>());
        _paymentRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Payment>());
        _movementRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<StockMovement>());
        _productRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Product>());
        _planning.Setup(s => s.GetSuggestionsAsync()).ReturnsAsync(new PlanningResultDto());
        _paymentService.Setup(s => s.GetBalancesAsync()).ReturnsAsync(new List<CustomerBalanceDto>());
        _reportService.Setup(s => s.GetProfitabilityAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>()))
            .ReturnsAsync(new ProfitabilityDto());
        _auditService.Setup(s => s.GetRecentAsync(It.IsAny<int>())).ReturnsAsync(new List<AuditLogDto>());

        return new(
            _productRepo.Object,
            _customerRepo.Object,
            _movementRepo.Object,
            _invoiceRepo.Object,
            _stockRepo.Object,
            _salesOrderRepo.Object,
            _purchaseOrderRepo.Object,
            _productionOrderRepo.Object,
            _stockTransferRepo.Object,
            _paymentRepo.Object,
            _currentUser.Object,
            _planning.Object,
            _paymentService.Object,
            _reportService.Object,
            _auditService.Object);
    }

    [Fact]
    public async Task GetKpisAsync_ExcludesVariantsFromProductCount()
    {
        var service = CreateService();
        var mainId = Guid.NewGuid();
        _productRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Product>
        {
            new() { Id = mainId, Name = "Ana", Price = 100, CurrentStock = 2, ParentProductId = null },
            new() { Id = Guid.NewGuid(), Name = "Varyant", Price = 50, CurrentStock = 5, ParentProductId = mainId }
        });

        var kpis = await service.GetKpisAsync();

        Assert.Equal(1, kpis.TotalProducts);
    }

    [Fact]
    public async Task GetKpisAsync_StockValueUsesAverageCostNotSalesPrice()
    {
        var service = CreateService();
        var productId = Guid.NewGuid();
        _productRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Product>
        {
            new() { Id = productId, Name = "Panel", Price = 250, CurrentStock = 10 }
        });
        _stockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<ProductStock>
        {
            new() { ProductId = productId, Quantity = 10, AverageCost = 150 }
        });

        var kpis = await service.GetKpisAsync();

        Assert.Equal(1500, kpis.TotalStockValue);
        Assert.Equal(2500, kpis.TotalStockSalesValue);
    }

    [Fact]
    public async Task GetKpisAsync_SumsOpenReceivablesAndPayables()
    {
        var service = CreateService();
        _invoiceRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Invoice>
        {
            new()
            {
                Type = InvoiceType.Sales, DocumentKind = DocumentKind.Invoice,
                Status = InvoiceStatus.Issued, GrandTotal = 1000, PaidAmount = 600
            },
            new()
            {
                Type = InvoiceType.Sales, DocumentKind = DocumentKind.Invoice,
                Status = InvoiceStatus.Paid, GrandTotal = 500, PaidAmount = 500
            },
            new()
            {
                Type = InvoiceType.Sales, DocumentKind = DocumentKind.Invoice,
                Status = InvoiceStatus.Draft, GrandTotal = 900
            },
            new()
            {
                Type = InvoiceType.Purchase, DocumentKind = DocumentKind.Invoice,
                Status = InvoiceStatus.Issued, GrandTotal = 300
            }
        });

        var kpis = await service.GetKpisAsync();

        Assert.Equal(400, kpis.TotalReceivables);
        Assert.Equal(1, kpis.OpenReceivableCount);
        Assert.Equal(300, kpis.TotalPayables);
        Assert.Equal(1, kpis.OpenPayableCount);
    }

    [Fact]
    public async Task GetWeeklySalesAsync_ReturnsSevenChronologicalDaysWithZeroFill()
    {
        var service = CreateService();
        var today = DateTime.UtcNow.Date;
        _movementRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<StockMovement>
        {
            new()
            {
                Type = StockMovementType.Issue, Category = StockMovementCategory.Sales,
                Quantity = 2, UnitPrice = 100, CreatedAt = today.AddHours(9)
            }
        });

        var result = (await service.GetWeeklySalesAsync()).ToList();

        var dayNames = new[] { "Paz", "Pzt", "Sal", "Çar", "Per", "Cum", "Cmt" };
        Assert.Equal(7, result.Count);
        Assert.Equal(dayNames[(int)today.AddDays(-6).DayOfWeek], result[0].Day);
        Assert.Equal(dayNames[(int)today.DayOfWeek], result[6].Day);
        Assert.Equal(200, result[6].Total);
        Assert.All(result.Take(6), d => Assert.Equal(0, d.Total));
    }

    [Fact]
    public async Task GetWeeklySalesAsync_IgnoresNonSalesIssues()
    {
        var service = CreateService();
        var today = DateTime.UtcNow.Date;
        _movementRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<StockMovement>
        {
            new()
            {
                Type = StockMovementType.Issue, Category = StockMovementCategory.Production,
                Quantity = 5, UnitPrice = 80, CreatedAt = today.AddHours(8)
            },
            new()
            {
                Type = StockMovementType.Issue, Category = StockMovementCategory.Transfer,
                Quantity = 3, UnitPrice = 60, CreatedAt = today.AddHours(10)
            },
            new()
            {
                Type = StockMovementType.Issue, Category = StockMovementCategory.Adjustment,
                Quantity = 1, UnitPrice = 40, CreatedAt = today.AddHours(11)
            }
        });

        var result = (await service.GetWeeklySalesAsync()).ToList();

        Assert.All(result, d => Assert.Equal(0, d.Total));
    }

    [Fact]
    public async Task GetForCurrentUserAsync_ThrowsWhenRoleMissing()
    {
        var service = CreateService();
        _currentUser.Setup(c => c.Role).Returns((string?)null);
        await Assert.ThrowsAsync<UnauthorizedAppException>(() => service.GetForCurrentUserAsync());
    }

    [Fact]
    public async Task GetForCurrentUserAsync_ReturnsWarehousePayload()
    {
        var service = CreateService();
        _currentUser.Setup(c => c.Role).Returns(RoleNames.Warehouse);
        _invoiceRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Invoice>
        {
            new()
            {
                InvoiceNumber = "IRS-1", Type = InvoiceType.Purchase,
                DocumentKind = DocumentKind.Waybill, Status = InvoiceStatus.PendingWarehouse,
                GrandTotal = 100, IssueDate = DateTime.UtcNow.Date,
                Customer = new Customer { Name = "Tedarikçi A" }
            },
            new()
            {
                InvoiceNumber = "IRS-2", Type = InvoiceType.Sales,
                DocumentKind = DocumentKind.Waybill, Status = InvoiceStatus.PendingWarehouse,
                GrandTotal = 200, IssueDate = DateTime.UtcNow.Date,
                Customer = new Customer { Name = "Müşteri B" }
            }
        });
        _productRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Product>
        {
            new() { Name = "Kritik", Sku = "K-1", CurrentStock = 1, CriticalStockLevel = 5 }
        });

        var dto = await service.GetForCurrentUserAsync();

        Assert.Equal(RoleNames.Warehouse, dto.Role);
        Assert.NotNull(dto.Warehouse);
        Assert.Null(dto.Admin);
        Assert.Null(dto.Accounting);
        Assert.Equal(2, dto.Warehouse!.PendingApprovalCount);
        Assert.Equal(1, dto.Warehouse.PurchasePendingCount);
        Assert.Equal(1, dto.Warehouse.SalesPendingCount);
        Assert.Equal(1, dto.Warehouse.CriticalStockCount);
        Assert.Single(dto.Warehouse.CriticalStock);
    }

    [Fact]
    public async Task GetForCurrentUserAsync_AccountingIncludesMargin_SalesDoesNot()
    {
        var service = CreateService();
        _reportService.Setup(s => s.GetProfitabilityAsync(It.IsAny<DateTime?>(), It.IsAny<DateTime?>()))
            .ReturnsAsync(new ProfitabilityDto
            {
                TotalRevenue = 1000, TotalCost = 400, TotalMargin = 600, MarginPercent = 60
            });

        _currentUser.Setup(c => c.Role).Returns(RoleNames.Accounting);
        var accounting = await service.GetForCurrentUserAsync();
        Assert.NotNull(accounting.Accounting);
        Assert.Equal(1000, accounting.Accounting!.MonthRevenue);
        Assert.Equal(600, accounting.Accounting.MonthMargin);
        Assert.Null(accounting.Sales);

        _currentUser.Setup(c => c.Role).Returns(RoleNames.Sales);
        var sales = await service.GetForCurrentUserAsync();
        Assert.NotNull(sales.Sales);
        Assert.Null(sales.Accounting);
    }

    [Fact]
    public async Task GetForCurrentUserAsync_AdminQueuesAreCappedAtEight()
    {
        var service = CreateService();
        _currentUser.Setup(c => c.Role).Returns(RoleNames.Admin);
        _invoiceRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(
            Enumerable.Range(0, 12).Select(i => new Invoice
            {
                InvoiceNumber = $"W-{i}",
                Status = InvoiceStatus.PendingWarehouse,
                Type = InvoiceType.Sales,
                DocumentKind = DocumentKind.Waybill,
                IssueDate = DateTime.UtcNow.Date.AddDays(-i),
                Customer = new Customer { Name = $"C{i}" }
            }).ToList());

        var dto = await service.GetForCurrentUserAsync();

        Assert.Equal(12, dto.Admin!.PendingWarehouseCount);
        Assert.Equal(8, dto.Admin.PendingWarehouse.Count);
    }
}
