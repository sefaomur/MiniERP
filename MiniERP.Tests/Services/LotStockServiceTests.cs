using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.Services;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class LotStockServiceTests
{
    private readonly Mock<IInventoryLotRepository> _lotRepo = new();
    private readonly Mock<IProductRepository> _productRepo = new();

    private LotStockService CreateService() => new(_lotRepo.Object, _productRepo.Object);

    [Fact]
    public async Task ApplyEntryAsync_TrackLots_CreatesLotAndIncreasesStock()
    {
        var product = new Product { Id = Guid.NewGuid(), Name = "Panel", TrackLots = true, CurrentStock = 0 };
        var movement = new StockMovement { Quantity = 10, Type = StockMovementType.Entry };
        InventoryLot? added = null;
        _lotRepo.Setup(r => r.GetByProductAndLotNumberAsync(product.Id, "L1")).ReturnsAsync((InventoryLot?)null);
        _lotRepo.Setup(r => r.AddAsync(It.IsAny<InventoryLot>()))
            .Callback<InventoryLot>(l => added = l)
            .Returns(Task.CompletedTask);

        await CreateService().ApplyEntryAsync(product, movement, "L1", null);

        Assert.Equal(10, product.CurrentStock);
        Assert.NotNull(added);
        Assert.Equal("L1", added!.LotNumber);
        Assert.Equal(10, added.Quantity);
        Assert.Single(movement.Lots);
    }

    [Fact]
    public async Task ApplyIssueAsync_TrackLots_FefoConsumesEarliestExpiry()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Panel", TrackLots = true, CurrentStock = 15 };
        var lotA = new InventoryLot
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            LotNumber = "A",
            Quantity = 5,
            ExpiryDate = DateTime.UtcNow.Date.AddDays(10)
        };
        var lotB = new InventoryLot
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            LotNumber = "B",
            Quantity = 10,
            ExpiryDate = DateTime.UtcNow.Date.AddDays(30)
        };
        _lotRepo.Setup(r => r.GetAvailableFefoAsync(productId)).ReturnsAsync(new[] { lotA, lotB });

        var movement = new StockMovement { Quantity = 7, Type = StockMovementType.Issue };
        await CreateService().ApplyIssueAsync(product, movement);

        Assert.Equal(0, lotA.Quantity);
        Assert.Equal(8, lotB.Quantity);
        Assert.Equal(8, product.CurrentStock);
        Assert.Equal(2, movement.Lots.Count);
    }

    [Fact]
    public async Task ApplyEntryAsync_TrackLots_MissingLot_Throws()
    {
        var product = new Product { TrackLots = true, Name = "X", CurrentStock = 0 };
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().ApplyEntryAsync(product, new StockMovement { Quantity = 1 }, null));
    }
}
