using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.Services;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class ReportServiceTests
{
    private readonly Mock<IProductStockRepository> _stockRepo = new();
    private readonly Mock<IStockMovementRepository> _movementRepo = new();

    private ReportService CreateService() => new(_stockRepo.Object, _movementRepo.Object);

    [Fact]
    public async Task GetStockValuationAsync_ValuesStockAtAverageCost()
    {
        var product = new Product { Id = Guid.NewGuid(), Name = "Panel", Sku = "P-1", Price = 250 };
        var warehouse = new Warehouse { Id = Guid.NewGuid(), Code = "ANA", Name = "Ana Depo" };

        _stockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<ProductStock>
        {
            new()
            {
                ProductId = product.Id, Product = product,
                WarehouseId = warehouse.Id, Warehouse = warehouse,
                Quantity = 10, AverageCost = 150
            },
            // Stoğu olmayan satır rapora girmez.
            new()
            {
                ProductId = product.Id, Product = product,
                WarehouseId = Guid.NewGuid(), Warehouse = warehouse,
                Quantity = 0, AverageCost = 150
            }
        });

        var result = await CreateService().GetStockValuationAsync();

        var line = Assert.Single(result.Lines);
        Assert.Equal(1500, line.StockValue);
        Assert.Equal(2500, line.PotentialRevenue);
        Assert.Equal(1000, line.PotentialMargin);
        Assert.Equal(1500, result.TotalStockValue);
        Assert.Equal(0, result.MissingCostLineCount);
    }

    [Fact]
    public async Task GetStockValuationAsync_FlagsLinesWithoutCost()
    {
        var product = new Product { Id = Guid.NewGuid(), Name = "Kutu", Sku = "K-1", Price = 40 };
        _stockRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<ProductStock>
        {
            new() { ProductId = product.Id, Product = product, Quantity = 5, AverageCost = 0 }
        });

        var result = await CreateService().GetStockValuationAsync();

        Assert.Equal(1, result.MissingCostLineCount);
        Assert.Equal(0, result.TotalStockValue);
    }

    [Fact]
    public async Task GetProfitabilityAsync_ComputesMarginFromCogs()
    {
        var product = new Product { Id = Guid.NewGuid(), Name = "Panel", Sku = "P-1" };
        var other = new Product { Id = Guid.NewGuid(), Name = "Kutu", Sku = "K-1" };

        _movementRepo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<StockMovement>
        {
            new()
            {
                ProductId = product.Id, Product = product,
                Type = StockMovementType.Issue, Category = StockMovementCategory.Sales,
                Quantity = 4, UnitPrice = 400, UnitCost = 150,
                CreatedAt = DateTime.UtcNow.AddDays(-2)
            },
            // Üretim çıkışı satış değil → rapora girmez.
            new()
            {
                ProductId = other.Id, Product = other,
                Type = StockMovementType.Issue, Category = StockMovementCategory.Production,
                Quantity = 10, UnitPrice = 50, UnitCost = 20,
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            },
            // Dönem dışı satış → rapora girmez.
            new()
            {
                ProductId = product.Id, Product = product,
                Type = StockMovementType.Issue, Category = StockMovementCategory.Sales,
                Quantity = 100, UnitPrice = 400, UnitCost = 150,
                CreatedAt = DateTime.UtcNow.AddDays(-90)
            }
        });

        var result = await CreateService().GetProfitabilityAsync(
            DateTime.UtcNow.AddDays(-30), DateTime.UtcNow);

        var line = Assert.Single(result.Lines);
        Assert.Equal(product.Id, line.ProductId);
        Assert.Equal(4, line.SoldQuantity);
        Assert.Equal(1600, line.Revenue);
        Assert.Equal(600, line.Cost);
        Assert.Equal(1000, line.GrossMargin);
        Assert.Equal(62.5m, line.MarginPercent);
        Assert.Equal(1000, result.TotalMargin);
        Assert.Equal(62.5m, result.MarginPercent);
    }
}
