using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Invoice;
using MiniERP.Application.Services;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class InvoiceServiceTests
{
    private readonly Mock<IInvoiceRepository> _invoiceRepo = new();
    private readonly Mock<IProductRepository> _productRepo = new();
    private readonly Mock<IStockMovementRepository> _movementRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private InvoiceService CreateService() =>
        new(
            _invoiceRepo.Object,
            _productRepo.Object,
            _movementRepo.Object,
            _unitOfWork.Object);

    [Fact]
    public async Task ApproveWarehouseAsync_AppliesStockAndSetsIssued()
    {
        var invoiceId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Ürün", CurrentStock = 5 };
        var line = new InvoiceLine
        {
            ProductId = productId,
            ProductName = "Ürün",
            Quantity = 3,
            UnitPrice = 10,
            TaxAmount = 0,
            LineTotal = 30
        };
        var invoice = new Invoice
        {
            Id = invoiceId,
            Status = InvoiceStatus.PendingWarehouse,
            Type = InvoiceType.Purchase,
            DocumentKind = DocumentKind.Invoice,
            CustomerId = Guid.NewGuid(),
            Lines = { line }
        };

        _invoiceRepo.Setup(r => r.GetByIdAsync(invoiceId)).ReturnsAsync(invoice);
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        StockMovement? captured = null;
        _movementRepo.Setup(r => r.AddAsync(It.IsAny<StockMovement>()))
            .Callback<StockMovement>(m => captured = m)
            .Returns(Task.CompletedTask);

        var service = CreateService();
        var result = await service.ApproveWarehouseAsync(invoiceId);

        Assert.Equal(8, product.CurrentStock);
        Assert.Equal(InvoiceStatus.Issued, invoice.Status);
        Assert.Equal(InvoiceStatus.Issued, result.Status);
        Assert.NotNull(captured);
        Assert.Equal(StockMovementType.Entry, captured!.Type);
        Assert.Equal(StockMovementCategory.Purchase, captured.Category);
        Assert.Equal(captured.Id, line.StockMovementId);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(default), Times.Once);
    }

    [Fact]
    public async Task ApproveWarehouseAsync_SalesInsufficientStock_Throws()
    {
        var invoiceId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Ürün", CurrentStock = 1 };
        var invoice = new Invoice
        {
            Id = invoiceId,
            Status = InvoiceStatus.PendingWarehouse,
            Type = InvoiceType.Sales,
            Lines =
            {
                new InvoiceLine { ProductId = productId, Quantity = 5, UnitPrice = 10 }
            }
        };

        _invoiceRepo.Setup(r => r.GetByIdAsync(invoiceId)).ReturnsAsync(invoice);
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.ApproveWarehouseAsync(invoiceId));
        Assert.Equal(1, product.CurrentStock);
    }

    [Fact]
    public async Task ApproveWarehouseAsync_NotPending_Throws()
    {
        var invoiceId = Guid.NewGuid();
        _invoiceRepo.Setup(r => r.GetByIdAsync(invoiceId)).ReturnsAsync(new Invoice
        {
            Id = invoiceId,
            Status = InvoiceStatus.Issued
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.ApproveWarehouseAsync(invoiceId));
    }

    [Fact]
    public async Task DeleteAsync_PendingWarehouse_DeletesWithoutStockReversal()
    {
        var invoiceId = Guid.NewGuid();
        var invoice = new Invoice
        {
            Id = invoiceId,
            Status = InvoiceStatus.PendingWarehouse,
            Lines =
            {
                new InvoiceLine { ProductId = Guid.NewGuid(), Quantity = 2 }
            }
        };

        _invoiceRepo.Setup(r => r.GetByIdAsync(invoiceId)).ReturnsAsync(invoice);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var service = CreateService();
        await service.DeleteAsync(invoiceId);

        _movementRepo.Verify(r => r.GetByIdAsync(It.IsAny<Guid>()), Times.Never);
        _invoiceRepo.Verify(r => r.Delete(invoice), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ReversesStockAndDeletesLinkedMovements()
    {
        var invoiceId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var movementId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Ürün", CurrentStock = 10 };
        var movement = new StockMovement
        {
            Id = movementId,
            ProductId = productId,
            Type = StockMovementType.Entry,
            Quantity = 4
        };
        var invoice = new Invoice
        {
            Id = invoiceId,
            Status = InvoiceStatus.Issued,
            DocumentKind = DocumentKind.Invoice,
            Lines =
            {
                new InvoiceLine { StockMovementId = movementId, ProductId = productId, Quantity = 4 }
            }
        };

        _invoiceRepo.Setup(r => r.GetByIdAsync(invoiceId)).ReturnsAsync(invoice);
        _movementRepo.Setup(r => r.GetByIdAsync(movementId)).ReturnsAsync(movement);
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var service = CreateService();
        await service.DeleteAsync(invoiceId);

        Assert.Equal(6, product.CurrentStock);
        _movementRepo.Verify(r => r.Delete(movement), Times.Once);
        _invoiceRepo.Verify(r => r.Delete(invoice), Times.Once);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(default), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_PaidInvoice_Throws()
    {
        var invoiceId = Guid.NewGuid();
        _invoiceRepo.Setup(r => r.GetByIdAsync(invoiceId)).ReturnsAsync(new Invoice
        {
            Id = invoiceId,
            Status = InvoiceStatus.Paid
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(invoiceId));
        _unitOfWork.Verify(u => u.BeginTransactionAsync(default), Times.Never);
    }

    [Fact]
    public async Task UpdateStatusAsync_WaybillCannotBePaid()
    {
        var invoiceId = Guid.NewGuid();
        _invoiceRepo.Setup(r => r.GetByIdAsync(invoiceId)).ReturnsAsync(new Invoice
        {
            Id = invoiceId,
            DocumentKind = DocumentKind.Waybill,
            Status = InvoiceStatus.Issued
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.UpdateStatusAsync(invoiceId, new UpdateInvoiceStatusDto { Status = InvoiceStatus.Paid }));
    }

    [Fact]
    public async Task UpdateStatusAsync_PendingWarehouseCannotBePaid()
    {
        var invoiceId = Guid.NewGuid();
        _invoiceRepo.Setup(r => r.GetByIdAsync(invoiceId)).ReturnsAsync(new Invoice
        {
            Id = invoiceId,
            Status = InvoiceStatus.PendingWarehouse,
            DocumentKind = DocumentKind.Invoice
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.UpdateStatusAsync(invoiceId, new UpdateInvoiceStatusDto { Status = InvoiceStatus.Paid }));
    }
}
