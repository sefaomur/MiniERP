using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.Services;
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

    private DashboardService CreateService()
    {
        _customerRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Customer>());
        _invoiceRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Invoice>());
        _stockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<ProductStock>());

        return new(
            _productRepo.Object,
            _customerRepo.Object,
            _movementRepo.Object,
            _invoiceRepo.Object,
            _stockRepo.Object);
    }

    [Fact]
    public async Task GetKpisAsync_ExcludesVariantsFromProductCount()
    {
        var mainId = Guid.NewGuid();
        _productRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Product>
        {
            new() { Id = mainId, Name = "Ana", Price = 100, CurrentStock = 2, ParentProductId = null },
            new() { Id = Guid.NewGuid(), Name = "Varyant", Price = 50, CurrentStock = 5, ParentProductId = mainId }
        });

        var kpis = await CreateService().GetKpisAsync();

        Assert.Equal(1, kpis.TotalProducts);
    }

    [Fact]
    public async Task GetKpisAsync_StockValueUsesAverageCostNotSalesPrice()
    {
        var productId = Guid.NewGuid();
        _productRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Product>
        {
            new() { Id = productId, Name = "Panel", Price = 250, CurrentStock = 10 }
        });
        _customerRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Customer>());
        _invoiceRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Invoice>());
        _stockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<ProductStock>
        {
            new() { ProductId = productId, Quantity = 10, AverageCost = 150 }
        });

        var service = new DashboardService(
            _productRepo.Object, _customerRepo.Object, _movementRepo.Object,
            _invoiceRepo.Object, _stockRepo.Object);
        var kpis = await service.GetKpisAsync();

        Assert.Equal(1500, kpis.TotalStockValue);
        Assert.Equal(2500, kpis.TotalStockSalesValue);
    }

    [Fact]
    public async Task GetKpisAsync_SumsOpenReceivablesAndPayables()
    {
        _productRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Product>());
        _customerRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Customer>());
        _stockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<ProductStock>());
        _invoiceRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Invoice>
        {
            // Kalan 400 → alacak
            new()
            {
                Type = InvoiceType.Sales, DocumentKind = DocumentKind.Invoice,
                Status = InvoiceStatus.Issued, GrandTotal = 1000, PaidAmount = 600
            },
            // Kapanmış → sayılmaz
            new()
            {
                Type = InvoiceType.Sales, DocumentKind = DocumentKind.Invoice,
                Status = InvoiceStatus.Paid, GrandTotal = 500, PaidAmount = 500
            },
            // Taslak → sayılmaz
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

        var service = new DashboardService(
            _productRepo.Object, _customerRepo.Object, _movementRepo.Object,
            _invoiceRepo.Object, _stockRepo.Object);
        var kpis = await service.GetKpisAsync();

        Assert.Equal(400, kpis.TotalReceivables);
        Assert.Equal(1, kpis.OpenReceivableCount);
        Assert.Equal(300, kpis.TotalPayables);
        Assert.Equal(1, kpis.OpenPayableCount);
    }
}
