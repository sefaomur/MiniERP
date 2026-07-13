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
    public async Task CreateAsync_Entry_IncreasesStock()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Test", CurrentStock = 5 };

        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var service = CreateService();
        var result = await service.CreateAsync(new CreateStockMovementDto
        {
            ProductId = productId,
            Type = StockMovementType.Entry,
            Quantity = 3,
            UnitPrice = 100
        });

        Assert.Equal(8, product.CurrentStock);
        _movementRepo.Verify(r => r.AddAsync(It.IsAny<StockMovement>()), Times.Once);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(default), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_Issue_InsufficientStock_ThrowsBusinessRuleException()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Test", CurrentStock = 2 };

        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);

        var service = CreateService();

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(new CreateStockMovementDto
        {
            ProductId = productId,
            Type = StockMovementType.Issue,
            Quantity = 5,
            UnitPrice = 50
        }));

        _unitOfWork.Verify(u => u.BeginTransactionAsync(default), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_Issue_UsesSubmittedUnitPrice()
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
            Type = StockMovementType.Issue,
            Quantity = 1,
            UnitPrice = 120
        });

        Assert.NotNull(captured);
        Assert.Equal(120, captured!.UnitPrice);
    }
}
