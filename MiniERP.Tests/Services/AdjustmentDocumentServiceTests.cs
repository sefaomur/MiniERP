using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.AdjustmentDocument;
using MiniERP.Application.DTOs.TradeDocument;
using MiniERP.Application.Services;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class AdjustmentDocumentServiceTests
{
    private readonly Mock<IProductRepository> _products = new();
    private readonly Mock<IInvoiceRepository> _invoices = new();
    private readonly Mock<ICustomerRepository> _customers = new();
    private readonly Mock<ITaxDefinitionRepository> _taxes = new();
    private readonly Mock<IDocumentNumberService> _numbers = new();
    private readonly Mock<IAuditService> _audit = new();
    private readonly Mock<IUnitOfWork> _uow = new();

    private AdjustmentDocumentService CreateService()
    {
        _numbers.Setup(n => n.NextAsync(It.IsAny<string>()))
            .ReturnsAsync((string t) => $"{t}-2026-000001");
        _audit.Setup(a => a.LogAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        _uow.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);
        _taxes.Setup(t => t.GetByIdsAsync(It.IsAny<IEnumerable<Guid>>()))
            .ReturnsAsync(new List<TaxDefinition>());
        return new AdjustmentDocumentService(
            _products.Object,
            _invoices.Object,
            _customers.Object,
            _taxes.Object,
            _numbers.Object,
            _audit.Object,
            _uow.Object);
    }

    [Fact]
    public async Task CreateAsync_PriceCredit_SettlesSourceImmediately()
    {
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var sourceId = Guid.NewGuid();
        var source = new Invoice
        {
            Id = sourceId,
            InvoiceNumber = "SAT-1",
            CustomerId = customerId,
            Type = InvoiceType.Sales,
            DocumentKind = DocumentKind.Invoice,
            Status = InvoiceStatus.Issued,
            GrandTotal = 1200,
            PaidAmount = 0,
            Lines = { new InvoiceLine { ProductId = productId, Quantity = 10, UnitPrice = 100 } }
        };

        _customers.Setup(c => c.GetByIdAsync(customerId))
            .ReturnsAsync(new Customer { Id = customerId, Name = "Müşteri", Type = CustomerType.Customer });
        _invoices.Setup(i => i.GetByIdAsync(sourceId)).ReturnsAsync(source);
        _products.Setup(p => p.GetByIdAsync(productId))
            .ReturnsAsync(new Product { Id = productId, Name = "Ürün" });

        Invoice? captured = null;
        _invoices.Setup(i => i.AddAsync(It.IsAny<Invoice>()))
            .Callback<Invoice>(inv => captured = inv)
            .Returns(Task.CompletedTask);

        var result = await CreateService().CreateAsync(new CreateAdjustmentDocumentDto
        {
            CustomerId = customerId,
            Type = InvoiceType.Sales,
            DocumentKind = DocumentKind.CreditNote,
            SourceInvoiceId = sourceId,
            AffectsStock = false,
            Description = "Fiyat düzeltmesi",
            Lines =
            {
                new CreateTradeDocumentLineDto { ProductId = productId, Quantity = 1, UnitPrice = 200 }
            }
        });

        Assert.Equal(InvoiceStatus.Issued, result.Status);
        Assert.Equal(200, result.AppliedToSourceAmount);
        Assert.Equal(200, source.PaidAmount);
        Assert.False(captured!.AffectsStock);
        Assert.StartsWith("SAD-", captured.InvoiceNumber);
    }

    [Fact]
    public async Task CreateAsync_GoodsReturn_PendingWarehouseWithoutSettlement()
    {
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var sourceId = Guid.NewGuid();
        var source = new Invoice
        {
            Id = sourceId,
            InvoiceNumber = "SAT-1",
            CustomerId = customerId,
            Type = InvoiceType.Sales,
            DocumentKind = DocumentKind.Invoice,
            Status = InvoiceStatus.Issued,
            GrandTotal = 1200,
            Lines = { new InvoiceLine { ProductId = productId, Quantity = 10, UnitPrice = 100 } }
        };

        _customers.Setup(c => c.GetByIdAsync(customerId))
            .ReturnsAsync(new Customer { Id = customerId, Name = "Müşteri", Type = CustomerType.Customer });
        _invoices.Setup(i => i.GetByIdAsync(sourceId)).ReturnsAsync(source);
        _products.Setup(p => p.GetByIdAsync(productId))
            .ReturnsAsync(new Product { Id = productId, Name = "Ürün" });
        _invoices.Setup(i => i.AddAsync(It.IsAny<Invoice>())).Returns(Task.CompletedTask);

        var result = await CreateService().CreateAsync(new CreateAdjustmentDocumentDto
        {
            CustomerId = customerId,
            Type = InvoiceType.Sales,
            DocumentKind = DocumentKind.CreditNote,
            SourceInvoiceId = sourceId,
            AffectsStock = true,
            Lines =
            {
                new CreateTradeDocumentLineDto { ProductId = productId, Quantity = 2, UnitPrice = 100 }
            }
        });

        Assert.Equal(InvoiceStatus.PendingWarehouse, result.Status);
        Assert.Equal(0, result.AppliedToSourceAmount);
        Assert.Equal(0, source.PaidAmount);
        Assert.True(result.AffectsStock);
    }

    [Fact]
    public async Task CreateAsync_ReturnQtyExceedsSource_Throws()
    {
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var sourceId = Guid.NewGuid();
        _customers.Setup(c => c.GetByIdAsync(customerId))
            .ReturnsAsync(new Customer { Id = customerId, Type = CustomerType.Customer });
        _invoices.Setup(i => i.GetByIdAsync(sourceId)).ReturnsAsync(new Invoice
        {
            Id = sourceId,
            CustomerId = customerId,
            Type = InvoiceType.Sales,
            DocumentKind = DocumentKind.Invoice,
            Status = InvoiceStatus.Issued,
            Lines = { new InvoiceLine { ProductId = productId, Quantity = 2 } }
        });

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().CreateAsync(new CreateAdjustmentDocumentDto
            {
                CustomerId = customerId,
                Type = InvoiceType.Sales,
                DocumentKind = DocumentKind.CreditNote,
                SourceInvoiceId = sourceId,
                AffectsStock = true,
                Lines =
                {
                    new CreateTradeDocumentLineDto { ProductId = productId, Quantity = 5, UnitPrice = 10 }
                }
            }));
    }
}

public class CreditSettlementHelperTests
{
    [Fact]
    public void Apply_CapsAtSourceRemaining()
    {
        var credit = new Invoice
        {
            DocumentKind = DocumentKind.CreditNote,
            GrandTotal = 500,
            AppliedToSourceAmount = 0
        };
        var source = new Invoice
        {
            DocumentKind = DocumentKind.Invoice,
            Status = InvoiceStatus.Issued,
            GrandTotal = 300,
            PaidAmount = 0
        };

        var applied = CreditSettlementHelper.Apply(credit, source);

        Assert.Equal(300, applied);
        Assert.Equal(300, source.PaidAmount);
        Assert.Equal(InvoiceStatus.Paid, source.Status);
        Assert.Equal(300, credit.AppliedToSourceAmount);
    }

    [Fact]
    public void Reverse_RestoresSource()
    {
        var credit = new Invoice
        {
            DocumentKind = DocumentKind.CreditNote,
            GrandTotal = 200,
            AppliedToSourceAmount = 200,
            PaidAmount = 200
        };
        var source = new Invoice
        {
            Status = InvoiceStatus.Paid,
            GrandTotal = 500,
            PaidAmount = 200
        };

        CreditSettlementHelper.Reverse(credit, source);

        Assert.Equal(0, source.PaidAmount);
        Assert.Equal(InvoiceStatus.Issued, source.Status);
        Assert.Equal(0, credit.AppliedToSourceAmount);
    }
}
