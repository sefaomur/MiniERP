using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.TradeDocument;
using MiniERP.Application.Services;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class TradeDocumentServiceTests
{
    private readonly Mock<IProductRepository> _productRepo = new();
    private readonly Mock<IInvoiceRepository> _invoiceRepo = new();
    private readonly Mock<ICustomerRepository> _customerRepo = new();
    private readonly Mock<ITaxDefinitionRepository> _taxDefinitionRepo = new();
    private readonly Mock<IDocumentNumberService> _docNumbers = new();
    private readonly Mock<IAuditService> _audit = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private TradeDocumentService CreateService()
    {
        _docNumbers.Setup(d => d.NextAsync(It.IsAny<string>()))
            .ReturnsAsync((string t) => $"{t}-2026-000001");
        _audit.Setup(a => a.LogAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        return new(
            _productRepo.Object,
            _invoiceRepo.Object,
            _customerRepo.Object,
            _taxDefinitionRepo.Object,
            _docNumbers.Object,
            _audit.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task CreatePurchaseDocumentAsync_CreatesPendingInvoiceWithoutStockMovements()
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
        _invoiceRepo.Setup(r => r.ExternalNumberExistsAsync(supplierId, "TED-001", DocumentKind.Invoice)).ReturnsAsync(false);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        Invoice? capturedInvoice = null;
        _invoiceRepo.Setup(r => r.AddAsync(It.IsAny<Invoice>()))
            .Callback<Invoice>(i => capturedInvoice = i)
            .Returns(Task.CompletedTask);

        var service = CreateService();
        var result = await service.CreatePurchaseDocumentAsync(new CreatePurchaseDocumentDto
        {
            SupplierId = supplierId,
            ExternalDocumentNumber = "TED-001",
            DocumentKind = DocumentKind.Invoice,
            Lines = new List<CreateTradeDocumentLineDto>
            {
                new() { ProductId = product1Id, Quantity = 2, UnitPrice = 100 },
                new() { ProductId = product2Id, Quantity = 3, UnitPrice = 50 }
            }
        });

        Assert.Equal(5, product1.CurrentStock);
        Assert.Equal(10, product2.CurrentStock);
        Assert.NotNull(capturedInvoice);
        Assert.Equal(InvoiceStatus.PendingWarehouse, capturedInvoice!.Status);
        Assert.Equal(InvoiceType.Purchase, capturedInvoice.Type);
        Assert.Equal(2, capturedInvoice.Lines.Count);
        Assert.All(capturedInvoice.Lines, l => Assert.Null(l.StockMovementId));
        Assert.Equal("TED-001", capturedInvoice.ExternalInvoiceNumber);
        Assert.Equal(DocumentKind.Invoice, capturedInvoice.DocumentKind);
        Assert.Equal(350, capturedInvoice.SubTotal);
        Assert.Empty(result.StockMovementIds);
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
        _invoiceRepo.Setup(r => r.ExternalNumberExistsAsync(supplierId, "TED-001", DocumentKind.Invoice)).ReturnsAsync(true);

        var service = CreateService();
        await Assert.ThrowsAsync<ConflictException>(() => service.CreatePurchaseDocumentAsync(
            new CreatePurchaseDocumentDto
            {
                SupplierId = supplierId,
                ExternalDocumentNumber = "TED-001",
                Lines = new List<CreateTradeDocumentLineDto>
                {
                    new() { ProductId = Guid.NewGuid(), Quantity = 1, UnitPrice = 10 }
                }
            }));

        _unitOfWork.Verify(u => u.BeginTransactionAsync(default), Times.Never);
    }

    [Fact]
    public async Task CreateSalesDocumentAsync_DoesNotCheckStockAtCreate()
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
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        Invoice? capturedInvoice = null;
        _invoiceRepo.Setup(r => r.AddAsync(It.IsAny<Invoice>()))
            .Callback<Invoice>(i => capturedInvoice = i)
            .Returns(Task.CompletedTask);

        var service = CreateService();
        await service.CreateSalesDocumentAsync(new CreateSalesDocumentDto
        {
            CustomerId = customerId,
            Lines = new List<CreateTradeDocumentLineDto>
            {
                new() { ProductId = productId, Quantity = 5, UnitPrice = 100 }
            }
        });

        Assert.Equal(1, product.CurrentStock);
        Assert.Equal(InvoiceStatus.PendingWarehouse, capturedInvoice!.Status);
    }

    [Fact]
    public async Task CreateSalesDocumentAsync_CreatesPendingInvoiceWithMultipleLines()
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

        Assert.Equal(10, product1.CurrentStock);
        Assert.Equal(8, product2.CurrentStock);
        Assert.NotNull(capturedInvoice);
        Assert.Equal(InvoiceStatus.PendingWarehouse, capturedInvoice!.Status);
        Assert.Equal(InvoiceType.Sales, capturedInvoice.Type);
        Assert.Null(capturedInvoice.ExternalInvoiceNumber);
        Assert.Equal(2, capturedInvoice.Lines.Count);
        Assert.Equal(280, capturedInvoice.SubTotal);
        Assert.Equal(2, result.Lines.Count);
        Assert.Empty(result.StockMovementIds);
    }

    [Fact]
    public async Task CreatePurchaseDocumentAsync_Waybill_UsesAirPrefixAndPendingStatus()
    {
        var supplierId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Ürün", CurrentStock = 1 };

        _customerRepo.Setup(r => r.GetByIdAsync(supplierId)).ReturnsAsync(new Customer
        {
            Id = supplierId,
            Name = "Tedarikçi",
            Type = CustomerType.Supplier
        });
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _invoiceRepo.Setup(r => r.ExternalNumberExistsAsync(supplierId, "IRS-99", DocumentKind.Waybill)).ReturnsAsync(false);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        Invoice? capturedInvoice = null;
        _invoiceRepo.Setup(r => r.AddAsync(It.IsAny<Invoice>()))
            .Callback<Invoice>(i => capturedInvoice = i)
            .Returns(Task.CompletedTask);

        var service = CreateService();
        var result = await service.CreatePurchaseDocumentAsync(new CreatePurchaseDocumentDto
        {
            SupplierId = supplierId,
            DocumentKind = DocumentKind.Waybill,
            ExternalDocumentNumber = "IRS-99",
            Lines = new List<CreateTradeDocumentLineDto>
            {
                new() { ProductId = productId, Quantity = 1, UnitPrice = 40 }
            }
        });

        Assert.Equal(1, product.CurrentStock);
        Assert.NotNull(capturedInvoice);
        Assert.Equal(InvoiceStatus.PendingWarehouse, capturedInvoice!.Status);
        Assert.Equal(DocumentKind.Waybill, capturedInvoice.DocumentKind);
        Assert.Equal("IRS-99", capturedInvoice.ExternalInvoiceNumber);
        Assert.StartsWith("AIR-", capturedInvoice.InvoiceNumber);
        Assert.Equal(DocumentKind.Waybill, result.DocumentKind);
    }
}
