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
    private readonly Mock<IProductStockRepository> _stockRepo = new();
    private readonly Guid _warehouseId = Guid.NewGuid();

    private LotStockService CreateService() =>
        new(_lotRepo.Object, _productRepo.Object, _stockRepo.Object);

    private void SetupBalance(Guid productId, int qty)
    {
        var balance = new ProductStock
        {
            ProductId = productId,
            WarehouseId = _warehouseId,
            Quantity = qty
        };
        _stockRepo.Setup(r => r.GetAsync(productId, _warehouseId)).ReturnsAsync(balance);
    }

    [Fact]
    public async Task ApplyEntryAsync_TrackLots_CreatesLotAndIncreasesStock()
    {
        var product = new Product { Id = Guid.NewGuid(), Name = "Panel", TrackLots = true, CurrentStock = 0 };
        var movement = new StockMovement
        {
            Quantity = 10,
            Type = StockMovementType.Entry,
            WarehouseId = _warehouseId
        };
        SetupBalance(product.Id, 0);
        InventoryLot? added = null;
        _lotRepo.Setup(r => r.GetByProductWarehouseAndLotAsync(product.Id, _warehouseId, "L1"))
            .ReturnsAsync((InventoryLot?)null);
        _lotRepo.Setup(r => r.AddAsync(It.IsAny<InventoryLot>()))
            .Callback<InventoryLot>(l => added = l)
            .Returns(Task.CompletedTask);

        await CreateService().ApplyEntryAsync(product, movement, "L1", new DateTime(2027, 6, 1));

        Assert.Equal(10, product.CurrentStock);
        Assert.NotNull(added);
        Assert.Equal("L1", added!.LotNumber);
        Assert.Equal(_warehouseId, added.WarehouseId);
        Assert.Equal(10, added.Quantity);
        Assert.Equal(new DateTime(2027, 6, 1), added.ExpiryDate);
        Assert.Single(movement.Lots);
    }

    [Fact]
    public async Task ApplyEntryAsync_TrackLots_WithoutExpiry_Throws()
    {
        var product = new Product { Id = Guid.NewGuid(), Name = "Panel", TrackLots = true };
        var movement = new StockMovement
        {
            Quantity = 5,
            Type = StockMovementType.Entry,
            WarehouseId = _warehouseId
        };
        SetupBalance(product.Id, 0);
        _lotRepo.Setup(r => r.GetByProductWarehouseAndLotAsync(product.Id, _warehouseId, "L1"))
            .ReturnsAsync((InventoryLot?)null);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().ApplyEntryAsync(product, movement, "L1", null));
    }

    [Fact]
    public async Task ApplyIssueAsync_TrackLots_FefoConsumesEarliestExpiry()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Panel", TrackLots = true, CurrentStock = 15 };
        var movement = new StockMovement
        {
            Quantity = 7,
            Type = StockMovementType.Issue,
            WarehouseId = _warehouseId
        };
        SetupBalance(productId, 15);
        var lotA = new InventoryLot
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            WarehouseId = _warehouseId,
            LotNumber = "A",
            Quantity = 5,
            ExpiryDate = DateTime.UtcNow.Date.AddDays(10)
        };
        var lotB = new InventoryLot
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            WarehouseId = _warehouseId,
            LotNumber = "B",
            Quantity = 10,
            ExpiryDate = DateTime.UtcNow.Date.AddDays(30)
        };
        _lotRepo.Setup(r => r.GetAvailableFefoAsync(productId, _warehouseId))
            .ReturnsAsync(new List<InventoryLot> { lotA, lotB });

        await CreateService().ApplyIssueAsync(product, movement);

        Assert.Equal(0, lotA.Quantity);
        Assert.Equal(8, lotB.Quantity);
        Assert.Equal(8, product.CurrentStock);
        Assert.Equal(2, movement.Lots.Count);
    }

    [Fact]
    public async Task ApplyEntryAsync_TrackLots_MissingLot_Throws()
    {
        var product = new Product { TrackLots = true, Name = "X", CurrentStock = 0, Id = Guid.NewGuid() };
        var movement = new StockMovement { Quantity = 1, WarehouseId = _warehouseId };
        SetupBalance(product.Id, 0);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().ApplyEntryAsync(product, movement, null));
    }

    [Fact]
    public async Task ReserveAsync_IncreasesReserved_AndBlocksFreeIssue()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Panel", TrackLots = false, CurrentStock = 10 };
        SetupBalance(productId, 10);

        await CreateService().ReserveAsync(product, _warehouseId, 7);

        var balance = await _stockRepo.Object.GetAsync(productId, _warehouseId);
        Assert.Equal(7, balance!.ReservedQuantity);

        var movement = new StockMovement
        {
            Quantity = 5,
            Type = StockMovementType.Issue,
            WarehouseId = _warehouseId
        };
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().ApplyIssueAsync(product, movement));
    }

    [Fact]
    public async Task ApplyIssueAsync_ConsumeReservation_DecrementsBoth()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Panel", TrackLots = false, CurrentStock = 10 };
        var balance = new ProductStock
        {
            ProductId = productId,
            WarehouseId = _warehouseId,
            Quantity = 10,
            ReservedQuantity = 4
        };
        _stockRepo.Setup(r => r.GetAsync(productId, _warehouseId)).ReturnsAsync(balance);

        var movement = new StockMovement
        {
            Quantity = 4,
            Type = StockMovementType.Issue,
            WarehouseId = _warehouseId
        };
        await CreateService().ApplyIssueAsync(product, movement, null, consumeReservation: true);

        Assert.Equal(6, balance.Quantity);
        Assert.Equal(0, balance.ReservedQuantity);
        Assert.Equal(6, product.CurrentStock);
    }

    [Fact]
    public async Task ApplyEntryAsync_RecalculatesWeightedAverageCost()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Panel", TrackLots = false, CurrentStock = 10 };
        var balance = new ProductStock
        {
            ProductId = productId,
            WarehouseId = _warehouseId,
            Quantity = 10,
            AverageCost = 100
        };
        _stockRepo.Setup(r => r.GetAsync(productId, _warehouseId)).ReturnsAsync(balance);

        var movement = new StockMovement
        {
            Quantity = 10,
            Type = StockMovementType.Entry,
            WarehouseId = _warehouseId,
            UnitPrice = 200
        };
        await CreateService().ApplyEntryAsync(product, movement, null);

        // (10 × 100 + 10 × 200) / 20 = 150
        Assert.Equal(150, balance.AverageCost);
        Assert.Equal(200, movement.UnitCost);
    }

    [Fact]
    public async Task ApplyEntryAsync_ExplicitUnitCost_WinsOverUnitPrice()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Mamül", TrackLots = false };
        var balance = new ProductStock { ProductId = productId, WarehouseId = _warehouseId };
        _stockRepo.Setup(r => r.GetAsync(productId, _warehouseId)).ReturnsAsync(balance);

        var movement = new StockMovement
        {
            Quantity = 5,
            Type = StockMovementType.Entry,
            WarehouseId = _warehouseId,
            UnitPrice = 500, // liste satış fiyatı
            UnitCost = 320   // üretim maliyeti
        };
        await CreateService().ApplyEntryAsync(product, movement, null);

        Assert.Equal(320, balance.AverageCost);
        Assert.Equal(1600, movement.CostTotal);
    }

    [Fact]
    public async Task ApplyIssueAsync_StampsAverageCostAndKeepsItUnchanged()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Panel", TrackLots = false, CurrentStock = 20 };
        var balance = new ProductStock
        {
            ProductId = productId,
            WarehouseId = _warehouseId,
            Quantity = 20,
            AverageCost = 150
        };
        _stockRepo.Setup(r => r.GetAsync(productId, _warehouseId)).ReturnsAsync(balance);

        var movement = new StockMovement
        {
            Quantity = 4,
            Type = StockMovementType.Issue,
            WarehouseId = _warehouseId,
            UnitPrice = 400
        };
        await CreateService().ApplyIssueAsync(product, movement);

        Assert.Equal(150, movement.UnitCost);
        Assert.Equal(600, movement.CostTotal);
        Assert.Equal(150, balance.AverageCost);
        Assert.Equal(16, balance.Quantity);
    }

    [Fact]
    public async Task ReverseAsync_Entry_RestoresPreviousAverageCost()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Panel", TrackLots = false, CurrentStock = 20 };
        var balance = new ProductStock
        {
            ProductId = productId,
            WarehouseId = _warehouseId,
            Quantity = 20,
            AverageCost = 150
        };
        _stockRepo.Setup(r => r.GetAsync(productId, _warehouseId)).ReturnsAsync(balance);

        // 10 adet × 200 girişi geri alınıyor → kalan 10 adet × 100
        var movement = new StockMovement
        {
            Quantity = 10,
            Type = StockMovementType.Entry,
            WarehouseId = _warehouseId,
            UnitCost = 200
        };
        await CreateService().ReverseAsync(product, movement);

        Assert.Equal(10, balance.Quantity);
        Assert.Equal(100, balance.AverageCost);
    }
}
