using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.StockTransfer;
using MiniERP.Application.Services;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using Moq;

namespace MiniERP.Tests.Services;

public class StockTransferServiceTests
{
    private readonly Mock<IStockTransferRepository> _transferRepo = new();
    private readonly Mock<IWarehouseRepository> _warehouseRepo = new();
    private readonly Mock<IProductRepository> _productRepo = new();
    private readonly Mock<IStockMovementRepository> _movementRepo = new();
    private readonly Mock<ILotStockService> _lotStock = new();
    private readonly Mock<IDocumentNumberService> _docNumbers = new();
    private readonly Mock<IAuditService> _audit = new();
    private readonly Mock<IUnitOfWork> _uow = new();

    private StockTransferService CreateService()
    {
        _audit.Setup(a => a.LogAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        _uow.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);
        return new(
            _transferRepo.Object,
            _warehouseRepo.Object,
            _productRepo.Object,
            _movementRepo.Object,
            _lotStock.Object,
            _docNumbers.Object,
            _audit.Object,
            _uow.Object);
    }

    [Fact]
    public async Task CreateAsync_SameWarehouse_Throws()
    {
        var wh = Guid.NewGuid();
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().CreateAsync(new CreateStockTransferDto
            {
                FromWarehouseId = wh,
                ToWarehouseId = wh,
                Lines = [new CreateStockTransferLineDto { ProductId = Guid.NewGuid(), Quantity = 1 }]
            }));
    }

    [Fact]
    public async Task CreateAsync_TrackLotsWithoutLot_Throws()
    {
        var fromId = Guid.NewGuid();
        var toId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        _warehouseRepo.Setup(r => r.GetByIdAsync(fromId)).ReturnsAsync(new Warehouse
        {
            Id = fromId,
            Code = "ANA",
            Name = "Ana",
            IsActive = true
        });
        _warehouseRepo.Setup(r => r.GetByIdAsync(toId)).ReturnsAsync(new Warehouse
        {
            Id = toId,
            Code = "SUB",
            Name = "Şube",
            IsActive = true
        });
        _docNumbers.Setup(d => d.NextAsync(It.IsAny<string>())).ReturnsAsync("TRS-2026-000001");
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(new Product
        {
            Id = productId,
            Name = "Panel",
            TrackLots = true
        });

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().CreateAsync(new CreateStockTransferDto
            {
                FromWarehouseId = fromId,
                ToWarehouseId = toId,
                CompleteImmediately = false,
                Lines = [new CreateStockTransferLineDto { ProductId = productId, Quantity = 5 }]
            }));
    }

    [Fact]
    public async Task CreateAsync_Draft_PersistsWithoutCompleting()
    {
        var fromId = Guid.NewGuid();
        var toId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        StockTransfer? saved = null;

        _warehouseRepo.Setup(r => r.GetByIdAsync(fromId)).ReturnsAsync(new Warehouse
        {
            Id = fromId,
            Code = "ANA",
            Name = "Ana",
            IsActive = true
        });
        _warehouseRepo.Setup(r => r.GetByIdAsync(toId)).ReturnsAsync(new Warehouse
        {
            Id = toId,
            Code = "SUB",
            Name = "Şube",
            IsActive = true
        });
        _docNumbers.Setup(d => d.NextAsync(It.IsAny<string>())).ReturnsAsync("TRS-2026-000001");
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(new Product
        {
            Id = productId,
            Name = "Panel",
            Sku = "P1",
            TrackLots = false
        });
        _transferRepo.Setup(r => r.AddAsync(It.IsAny<StockTransfer>()))
            .Callback<StockTransfer>(t =>
            {
                t.Id = Guid.NewGuid();
                saved = t;
            })
            .Returns(Task.CompletedTask);
        _transferRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(() => saved);

        var result = await CreateService().CreateAsync(new CreateStockTransferDto
        {
            FromWarehouseId = fromId,
            ToWarehouseId = toId,
            CompleteImmediately = false,
            Lines = [new CreateStockTransferLineDto { ProductId = productId, Quantity = 3 }]
        });

        Assert.Equal("TRS-2026-000001", result.TransferNumber);
        Assert.NotNull(saved);
        Assert.Single(saved!.Lines);
        _lotStock.Verify(
            l => l.ApplyIssueAsync(It.IsAny<Product>(), It.IsAny<StockMovement>(), It.IsAny<string?>(), It.IsAny<bool>()),
            Times.Never);
    }
}
