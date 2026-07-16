using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.TaxDefinition;
using MiniERP.Application.DTOs.TradeDocument;
using MiniERP.Application.Services;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class TradeDocumentServiceTests
{
    private readonly Mock<IStockMovementRepository> _movementRepo = new();
    private readonly Mock<IProductRepository> _productRepo = new();
    private readonly Mock<IInvoiceRepository> _invoiceRepo = new();
    private readonly Mock<ICustomerRepository> _customerRepo = new();
    private readonly Mock<ITaxDefinitionRepository> _taxDefinitionRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private TradeDocumentService CreateService() =>
        new(
            _movementRepo.Object,
            _productRepo.Object,
            _invoiceRepo.Object,
            _customerRepo.Object,
            _taxDefinitionRepo.Object,
            _unitOfWork.Object);

    [Fact]
    public async Task CreatePurchaseDocumentAsync_CreatesMultipleMovementsAndSingleInvoice()
    {
        var supplierId = Guid.NewGuid();
        var product1Id = Guid.NewGuid();
        var product2Id = Guid.NewGuid();
        var product1 = new Product { Id = product1Id, Name = "Ürün A", CurrentStock = 5 };
        var product2 = new Product { Id = product2Id, Name = "Ürün B", CurrentStock = 10 };

        _customerRepo.Setup(r => r.GetByIdAsync(supplierId)).ReturnsAsync(new Customer
        {
            Id = supplierId,
            Name = "Tedarikçi A",
            Type = CustomerType.Supplier
        });
        _productRepo.Setup(r => r.GetByIdAsync(product1Id)).ReturnsAsync(product1);
        _productRepo.Setup(r => r.GetByIdAsync(product2Id)).ReturnsAsync(product2);
        _invoiceRepo.Setup(r => r.ExternalNumberExistsAsync(supplierId, "TED-001")).ReturnsAsync(false);
        _invoiceRepo.Setup(r => r.CountAsync()).ReturnsAsync(0);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var movements = new List<StockMovement>();
        _movementRepo.Setup(r => r.AddAsync(It.IsAny<StockMovement>()))
            .Callback<StockMovement>(m => movements.Add(m))
            .Returns(Task.CompletedTask);

        Invoice? capturedInvoice = null;
        _invoiceRepo.Setup(r => r.AddAsync(It.IsAny<Invoice>()))
            .Callback<Invoice>(i => capturedInvoice = i)
            .Returns(Task.CompletedTask);

        var service = CreateService();
        var result = await service.CreatePurchaseDocumentAsync(new CreatePurchaseDocumentDto
        {
            SupplierId = supplierId,
            SupplierInvoiceNumber = "TED-001",
            Lines = new List<CreateTradeDocumentLineDto>
            {
                new() { ProductId = product1Id, Quantity = 2, UnitPrice = 100 },
                new() { ProductId = product2Id, Quantity = 3, UnitPrice = 50 }
            }
        });

        Assert.Equal(7, product1.CurrentStock);
        Assert.Equal(13, product2.CurrentStock);
        Assert.Equal(2, movements.Count);
        Assert.NotNull(capturedInvoice);
        Assert.Equal(InvoiceType.Purchase, capturedInvoice!.Type);
        Assert.Equal(2, capturedInvoice.Lines.Count);
        Assert.Equal("TED-001", capturedInvoice.ExternalInvoiceNumber);
        Assert.Equal(350, capturedInvoice.SubTotal);
        Assert.Equal(2, result.StockMovementIds.Count);
        _movementRepo.Verify(r => r.AddAsync(It.IsAny<StockMovement>()), Times.Exactly(2));
        _unitOfWork.Verify(u => u.CommitTransactionAsync(default), Times.Once);
    }

    [Fact]
    public async Task CreatePurchaseDocumentAsync_DuplicateSupplierInvoice_ThrowsConflict()
    {
        var supplierId = Guid.NewGuid();
        _customerRepo.Setup(r => r.GetByIdAsync(supplierId)).ReturnsAsync(new Customer
        {
            Id = supplierId,
            Name = "Tedarikçi",
            Type = CustomerType.Supplier
        });
        _invoiceRepo.Setup(r => r.ExternalNumberExistsAsync(supplierId, "TED-001")).ReturnsAsync(true);

        var service = CreateService();
        await Assert.ThrowsAsync<ConflictException>(() => service.CreatePurchaseDocumentAsync(
            new CreatePurchaseDocumentDto
            {
                SupplierId = supplierId,
                SupplierInvoiceNumber = "TED-001",
                Lines = new List<CreateTradeDocumentLineDto>
                {
                    new() { ProductId = Guid.NewGuid(), Quantity = 1, UnitPrice = 10 }
                }
            }));

        _unitOfWork.Verify(u => u.BeginTransactionAsync(default), Times.Never);
    }

    [Fact]
    public async Task CreateSalesDocumentAsync_InsufficientStock_ThrowsBusinessRuleException()
    {
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Ürün", CurrentStock = 1 };

        _customerRepo.Setup(r => r.GetByIdAsync(customerId)).ReturnsAsync(new Customer
        {
            Id = customerId,
            Name = "Müşteri",
            Type = CustomerType.Customer
        });
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateSalesDocumentAsync(
            new CreateSalesDocumentDto
            {
                CustomerId = customerId,
                Lines = new List<CreateTradeDocumentLineDto>
                {
                    new() { ProductId = productId, Quantity = 5, UnitPrice = 100 }
                }
            }));
    }

    [Fact]
    public async Task CreateSalesDocumentAsync_CreatesSingleInvoiceWithMultipleLines()
    {
        var customerId = Guid.NewGuid();
        var product1Id = Guid.NewGuid();
        var product2Id = Guid.NewGuid();
        var product1 = new Product { Id = product1Id, Name = "Ürün A", CurrentStock = 10 };
        var product2 = new Product { Id = product2Id, Name = "Ürün B", CurrentStock = 8 };

        _customerRepo.Setup(r => r.GetByIdAsync(customerId)).ReturnsAsync(new Customer
        {
            Id = customerId,
            Name = "Müşteri A",
            Type = CustomerType.Customer
        });
        _productRepo.Setup(r => r.GetByIdAsync(product1Id)).ReturnsAsync(product1);
        _productRepo.Setup(r => r.GetByIdAsync(product2Id)).ReturnsAsync(product2);
        _invoiceRepo.Setup(r => r.CountAsync()).ReturnsAsync(1);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        Invoice? capturedInvoice = null;
        _invoiceRepo.Setup(r => r.AddAsync(It.IsAny<Invoice>()))
            .Callback<Invoice>(i => capturedInvoice = i)
            .Returns(Task.CompletedTask);

        var service = CreateService();
        var result = await service.CreateSalesDocumentAsync(new CreateSalesDocumentDto
        {
            CustomerId = customerId,
            Lines = new List<CreateTradeDocumentLineDto>
            {
                new() { ProductId = product1Id, Quantity = 2, UnitPrice = 100 },
                new() { ProductId = product2Id, Quantity = 1, UnitPrice = 80 }
            }
        });

        Assert.Equal(8, product1.CurrentStock);
        Assert.Equal(7, product2.CurrentStock);
        Assert.NotNull(capturedInvoice);
        Assert.Equal(InvoiceType.Sales, capturedInvoice!.Type);
        Assert.Null(capturedInvoice.ExternalInvoiceNumber);
        Assert.Equal(2, capturedInvoice.Lines.Count);
        Assert.Equal(280, capturedInvoice.SubTotal);
        Assert.Equal(2, result.Lines.Count);
    }
}
