using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.StockMovement;
using MiniERP.Application.DTOs.TaxDefinition;
using MiniERP.Application.Services;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class StockMovementServiceTests
{
    private readonly Mock<IStockMovementRepository> _movementRepo = new();
    private readonly Mock<IProductRepository> _productRepo = new();
    private readonly Mock<IInvoiceRepository> _invoiceRepo = new();
    private readonly Mock<ITaxDefinitionRepository> _taxDefinitionRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private StockMovementService CreateService() =>
        new(
            _movementRepo.Object,
            _productRepo.Object,
            _invoiceRepo.Object,
            _taxDefinitionRepo.Object,
            _unitOfWork.Object);

    [Fact]
    public async Task CreateAsync_Purchase_IncreasesStock()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Test", CurrentStock = 5 };

        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);
        Invoice? capturedInvoice = null;
        _invoiceRepo.Setup(r => r.AddAsync(It.IsAny<Invoice>()))
            .Callback<Invoice>(i => capturedInvoice = i)
            .Returns(Task.CompletedTask);

        var service = CreateService();
        var result = await service.CreateAsync(new CreateStockMovementDto
        {
            ProductId = productId,
            CustomerId = Guid.NewGuid(),
            Category = StockMovementCategory.Purchase,
            Quantity = 3,
            UnitPrice = 100,
            SupplierInvoiceNumber = "TED-2026-001"
        });

        Assert.Equal(8, product.CurrentStock);
        Assert.Equal(StockMovementType.Entry, result.Type);
        Assert.NotNull(capturedInvoice);
        Assert.Equal(InvoiceType.Purchase, capturedInvoice!.Type);
        Assert.Equal("TED-2026-001", capturedInvoice.ExternalInvoiceNumber);
        Assert.Equal(result.Id, capturedInvoice.Lines.Single().StockMovementId);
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
        Invoice? capturedInvoice = null;
        _invoiceRepo.Setup(r => r.AddAsync(It.IsAny<Invoice>()))
            .Callback<Invoice>(i => capturedInvoice = i)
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
        Assert.NotNull(capturedInvoice);
        Assert.Equal(InvoiceType.Sales, capturedInvoice!.Type);
        Assert.Null(capturedInvoice.ExternalInvoiceNumber);
        Assert.Equal(captured.Id, capturedInvoice.Lines.Single().StockMovementId);
    }

    [Fact]
    public async Task CreateAsync_CalculatesTaxAndLineTotal()
    {
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Test", CurrentStock = 10 };

        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);
        var taxId = Guid.NewGuid();
        var fixedTaxId = Guid.NewGuid();
        _taxDefinitionRepo.Setup(r => r.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync(new List<TaxDefinition>
            {
                new()
                {
                    Id = taxId,
                    Name = "KDV",
                    Code = "KDV",
                    CalculationType = TaxCalculationType.Percentage,
                    Applicability = TaxApplicability.Both,
                    IsActive = true
                },
                new()
                {
                    Id = fixedTaxId,
                    Name = "Damga",
                    Code = "DMG",
                    CalculationType = TaxCalculationType.FixedAmount,
                    Applicability = TaxApplicability.Purchase,
                    IsActive = true
                }
            });

        StockMovement? captured = null;
        _movementRepo.Setup(r => r.AddAsync(It.IsAny<StockMovement>()))
            .Callback<StockMovement>(m => captured = m)
            .Returns(Task.CompletedTask);

        var service = CreateService();
        await service.CreateAsync(new CreateStockMovementDto
        {
            ProductId = productId,
            CustomerId = Guid.NewGuid(),
            Category = StockMovementCategory.Purchase,
            Quantity = 2,
            UnitPrice = 100,
            Taxes = new List<SelectedTaxDto>
            {
                new() { TaxDefinitionId = taxId, Value = 20 },
                new() { TaxDefinitionId = fixedTaxId, Value = 15 }
            },
            SupplierInvoiceNumber = "TED-2026-002"
        });

        // Net: 200, KDV: 40, sabit vergi: 15, toplam: 255
        Assert.NotNull(captured);
        Assert.Equal(55, captured!.TaxAmount);
        Assert.Equal(255, captured.LineTotal);
        Assert.Equal(2, captured.Taxes.Count);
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
        _invoiceRepo.Verify(r => r.AddAsync(It.IsAny<Invoice>()), Times.Never);
    }
}
