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
    public async Task CreateAsync_Purchase_ThrowsAndRedirectsToTradeDocuments()
    {
        var service = CreateService();

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(new CreateStockMovementDto
        {
            ProductId = Guid.NewGuid(),
            CustomerId = Guid.NewGuid(),
            Category = StockMovementCategory.Purchase,
            Quantity = 3,
            UnitPrice = 100,
            SupplierInvoiceNumber = "TED-2026-001"
        }));

        Assert.Contains("purchase-documents", ex.Message);
        _unitOfWork.Verify(u => u.BeginTransactionAsync(default), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_Sales_ThrowsAndRedirectsToTradeDocuments()
    {
        var productId = Guid.NewGuid();
        _productRepo.Setup(r => r.GetByIdAsync(productId))
            .ReturnsAsync(new Product { Id = productId, Name = "Test", CurrentStock = 2 });

        var service = CreateService();

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(new CreateStockMovementDto
        {
            ProductId = productId,
            CustomerId = Guid.NewGuid(),
            Category = StockMovementCategory.Sales,
            Quantity = 5,
            UnitPrice = 50
        }));

        Assert.Contains("sales-documents", ex.Message);
        _unitOfWork.Verify(u => u.BeginTransactionAsync(default), Times.Never);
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
        _movementRepo.Verify(r => r.AddAsync(It.IsAny<StockMovement>()), Times.Once);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(default), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_Adjustment_InsufficientStock_Throws()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Test", CurrentStock = 2 };

        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);

        var service = CreateService();

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(new CreateStockMovementDto
        {
            ProductId = productId,
            Category = StockMovementCategory.Adjustment,
            Type = StockMovementType.Issue,
            Quantity = 5,
            UnitPrice = 0
        }));

        _unitOfWork.Verify(u => u.BeginTransactionAsync(default), Times.Never);
    }
}
