using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.StockMovement;
using MiniERP.Application.Services;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class StockMovementServiceTests
{
    private readonly Mock<IStockMovementRepository> _movementRepo = new();
    private readonly Mock<IProductRepository> _productRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private StockMovementService CreateService() =>
        new(_movementRepo.Object, _productRepo.Object, _unitOfWork.Object);

    [Fact]
    public async Task CreateAsync_Purchase_IncreasesStock()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Test", CurrentStock = 5 };

        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var service = CreateService();
        var result = await service.CreateAsync(new CreateStockMovementDto
        {
            ProductId = productId,
            Category = StockMovementCategory.Purchase,
            Quantity = 3,
            UnitPrice = 100
        });

        Assert.Equal(8, product.CurrentStock);
        Assert.Equal(StockMovementType.Entry, result.Type);
        _movementRepo.Verify(r => r.AddAsync(It.IsAny<StockMovement>()), Times.Once);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(default), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_Sales_InsufficientStock_ThrowsBusinessRuleException()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Test", CurrentStock = 2 };

        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);

        var service = CreateService();

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(new CreateStockMovementDto
        {
            ProductId = productId,
            CustomerId = Guid.NewGuid(),
            Category = StockMovementCategory.Sales,
            Quantity = 5,
            UnitPrice = 50
        }));

        _unitOfWork.Verify(u => u.BeginTransactionAsync(default), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_Sales_UsesSubmittedUnitPrice()
    {
        var productId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Test", CurrentStock = 10 };

        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        StockMovement? captured = null;
        _movementRepo.Setup(r => r.AddAsync(It.IsAny<StockMovement>()))
            .Callback<StockMovement>(m => captured = m)
            .Returns(Task.CompletedTask);

        var service = CreateService();
        await service.CreateAsync(new CreateStockMovementDto
        {
            ProductId = productId,
            CustomerId = customerId,
            Category = StockMovementCategory.Sales,
            Quantity = 1,
            UnitPrice = 120
        });

        Assert.NotNull(captured);
        Assert.Equal(120, captured!.UnitPrice);
        Assert.Equal(StockMovementType.Issue, captured.Type);
    }

    [Fact]
    public async Task CreateAsync_CalculatesTaxAndLineTotal()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Test", CurrentStock = 10 };

        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        StockMovement? captured = null;
        _movementRepo.Setup(r => r.AddAsync(It.IsAny<StockMovement>()))
            .Callback<StockMovement>(m => captured = m)
            .Returns(Task.CompletedTask);

        var service = CreateService();
        await service.CreateAsync(new CreateStockMovementDto
        {
            ProductId = productId,
            Category = StockMovementCategory.Purchase,
            Quantity = 2,
            UnitPrice = 100,
            TaxRate = 20
        });

        // Net: 2 * 100 = 200, Tax: 200 * %20 = 40, Total: 240
        Assert.NotNull(captured);
        Assert.Equal(40, captured!.TaxAmount);
        Assert.Equal(240, captured.LineTotal);
    }

    [Fact]
    public async Task CreateAsync_Adjustment_Issue_DecreasesStock()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Test", CurrentStock = 10 };

        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var service = CreateService();
        await service.CreateAsync(new CreateStockMovementDto
        {
            ProductId = productId,
            Category = StockMovementCategory.Adjustment,
            Type = StockMovementType.Issue,
            Quantity = 3,
            UnitPrice = 0
        });

        Assert.Equal(7, product.CurrentStock);
    }
}
