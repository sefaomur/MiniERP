using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Invoice;
using MiniERP.Application.Services;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class InvoiceServiceTests
{
    private readonly Mock<IInvoiceRepository> _invoiceRepo = new();
    private readonly Mock<IProductRepository> _productRepo = new();
    private readonly Mock<IStockMovementRepository> _movementRepo = new();
    private readonly Mock<ILotStockService> _lotStock = new();
    private readonly Mock<IDocumentNumberService> _docNumbers = new();
    private readonly Mock<IAuditService> _audit = new();
    private readonly Mock<IWarehouseService> _warehouses = new();
    private readonly Mock<ISalesOrderRepository> _salesOrderRepo = new();
    private readonly Mock<IPurchaseOrderRepository> _purchaseOrderRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private InvoiceService CreateService()
    {
        _lotStock.Setup(s => s.ApplyEntryAsync(It.IsAny<Product>(), It.IsAny<StockMovement>(), It.IsAny<string?>(), It.IsAny<DateTime?>()))
            .Callback<Product, StockMovement, string?, DateTime?>((p, m, _, _) =>
            {
                p.CurrentStock += m.Quantity;
            })
            .Returns(Task.CompletedTask);
        _lotStock.Setup(s => s.ApplyIssueAsync(It.IsAny<Product>(), It.IsAny<StockMovement>(), It.IsAny<string?>(), It.IsAny<bool>()))
            .Callback<Product, StockMovement, string?, bool>((p, m, _, _) =>
            {
                if (p.CurrentStock < m.Quantity)
                    throw new BusinessRuleException("Yetersiz stok");
                p.CurrentStock -= m.Quantity;
            })
            .Returns(Task.CompletedTask);
        _lotStock.Setup(s => s.ReverseAsync(It.IsAny<Product>(), It.IsAny<StockMovement>()))
            .Callback<Product, StockMovement>((p, m) =>
            {
                if (m.Type == StockMovementType.Entry)
                    p.CurrentStock -= m.Quantity;
                else
                    p.CurrentStock += m.Quantity;
            })
            .Returns(Task.CompletedTask);
        _lotStock.Setup(s => s.ReserveAsync(It.IsAny<Product>(), It.IsAny<Guid>(), It.IsAny<int>()))
            .Returns(Task.CompletedTask);
        _docNumbers.Setup(d => d.NextAsync(It.IsAny<string>()))
            .ReturnsAsync((string t) => $"{t}-2026-000001");
        _audit.Setup(a => a.LogAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        _warehouses.Setup(w => w.ResolveWarehouseIdAsync(It.IsAny<Guid?>()))
            .ReturnsAsync(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        _salesOrderRepo.Setup(r => r.GetByFulfilledInvoiceIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((SalesOrder?)null);
        _purchaseOrderRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((PurchaseOrder?)null);
        _invoiceRepo.Setup(r => r.ExternalNumberExistsAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<DocumentKind>()))
            .ReturnsAsync(false);

        return new(
            _invoiceRepo.Object,
            _productRepo.Object,
            _movementRepo.Object,
            _lotStock.Object,
            _docNumbers.Object,
            _audit.Object,
            _warehouses.Object,
            _salesOrderRepo.Object,
            _purchaseOrderRepo.Object,
            _unitOfWork.Object);
    }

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
    public async Task UpdateStatusAsync_CannotRevertIssuedToPendingWarehouse()
    {
        var invoiceId = Guid.NewGuid();
        _invoiceRepo.Setup(r => r.GetByIdAsync(invoiceId)).ReturnsAsync(new Invoice
        {
            Id = invoiceId,
            DocumentKind = DocumentKind.Invoice,
            Status = InvoiceStatus.Issued
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.UpdateStatusAsync(invoiceId, new UpdateInvoiceStatusDto { Status = InvoiceStatus.PendingWarehouse }));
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

    [Fact]
    public async Task CreateInvoiceFromWaybillAsync_CopiesLinesWithoutStockAndLinksSource()
    {
        var waybillId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var waybill = new Invoice
        {
            Id = waybillId,
            InvoiceNumber = "SIR-1",
            CustomerId = customerId,
            Customer = new Customer { Id = customerId, Name = "Müşteri" },
            Type = InvoiceType.Sales,
            DocumentKind = DocumentKind.Waybill,
            Status = InvoiceStatus.Issued,
            SubTotal = 100,
            TaxTotal = 20,
            GrandTotal = 120,
            Lines =
            {
                new InvoiceLine
                {
                    ProductId = productId,
                    ProductName = "Ürün",
                    Quantity = 2,
                    UnitPrice = 50,
                    TaxAmount = 20,
                    LineTotal = 120,
                    StockMovementId = Guid.NewGuid(),
                    Taxes =
                    {
                        new InvoiceLineTax
                        {
                            TaxDefinitionId = Guid.NewGuid(),
                            TaxName = "KDV",
                            TaxCode = "KDV18",
                            AppliedValue = 18,
                            TaxAmount = 20
                        }
                    }
                }
            }
        };

        _invoiceRepo.Setup(r => r.GetByIdAsync(waybillId)).ReturnsAsync(waybill);
        _invoiceRepo.Setup(r => r.GetBySourceWaybillIdAsync(waybillId)).ReturnsAsync((Invoice?)null);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        Invoice? captured = null;
        _invoiceRepo.Setup(r => r.AddAsync(It.IsAny<Invoice>()))
            .Callback<Invoice>(i =>
            {
                captured = i;
                i.Id = Guid.NewGuid();
            })
            .Returns(Task.CompletedTask);
        _invoiceRepo.Setup(r => r.GetByIdAsync(It.Is<Guid>(id => id != waybillId)))
            .ReturnsAsync(() => captured);

        var service = CreateService();
        var result = await service.CreateInvoiceFromWaybillAsync(waybillId);

        Assert.NotNull(captured);
        Assert.Equal(DocumentKind.Invoice, captured!.DocumentKind);
        Assert.Equal(InvoiceStatus.Issued, captured.Status);
        Assert.Equal(InvoiceType.Sales, captured.Type);
        Assert.Equal(waybillId, captured.SourceWaybillId);
        Assert.StartsWith("SAT-", captured.InvoiceNumber);
        Assert.Single(captured.Lines);
        Assert.Null(captured.Lines.First().StockMovementId);
        Assert.Equal(120, result.GrandTotal);
        Assert.Equal(waybillId, result.SourceWaybillId);
        _movementRepo.Verify(r => r.AddAsync(It.IsAny<StockMovement>()), Times.Never);
    }

    [Fact]
    public async Task CreateInvoiceFromWaybillAsync_AlreadyBilled_Throws()
    {
        var waybillId = Guid.NewGuid();
        _invoiceRepo.Setup(r => r.GetByIdAsync(waybillId)).ReturnsAsync(new Invoice
        {
            Id = waybillId,
            Type = InvoiceType.Sales,
            DocumentKind = DocumentKind.Waybill,
            Status = InvoiceStatus.Issued,
            Lines = { new InvoiceLine { ProductId = Guid.NewGuid(), Quantity = 1 } }
        });
        _invoiceRepo.Setup(r => r.GetBySourceWaybillIdAsync(waybillId))
            .ReturnsAsync(new Invoice { Id = Guid.NewGuid(), SourceWaybillId = waybillId });

        var service = CreateService();
        await Assert.ThrowsAsync<ConflictException>(() => service.CreateInvoiceFromWaybillAsync(waybillId));
        _invoiceRepo.Verify(r => r.AddAsync(It.IsAny<Invoice>()), Times.Never);
    }

    [Fact]
    public async Task CreateInvoiceFromWaybillAsync_Purchase_CreatesAlsWithoutStock()
    {
        var waybillId = Guid.NewGuid();
        var supplierId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var waybill = new Invoice
        {
            Id = waybillId,
            InvoiceNumber = "AIR-1",
            ExternalInvoiceNumber = "TED-IRS-9",
            CustomerId = supplierId,
            Customer = new Customer { Id = supplierId, Name = "Tedarikçi", Type = CustomerType.Supplier },
            Type = InvoiceType.Purchase,
            DocumentKind = DocumentKind.Waybill,
            Status = InvoiceStatus.Issued,
            SubTotal = 200,
            TaxTotal = 40,
            GrandTotal = 240,
            Lines =
            {
                new InvoiceLine
                {
                    ProductId = productId,
                    ProductName = "Hammadde",
                    Quantity = 4,
                    UnitPrice = 50,
                    TaxAmount = 40,
                    LineTotal = 240,
                    StockMovementId = Guid.NewGuid()
                }
            }
        };

        _invoiceRepo.Setup(r => r.GetByIdAsync(waybillId)).ReturnsAsync(waybill);
        _invoiceRepo.Setup(r => r.GetBySourceWaybillIdAsync(waybillId)).ReturnsAsync((Invoice?)null);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        Invoice? captured = null;
        _invoiceRepo.Setup(r => r.AddAsync(It.IsAny<Invoice>()))
            .Callback<Invoice>(i =>
            {
                captured = i;
                i.Id = Guid.NewGuid();
            })
            .Returns(Task.CompletedTask);
        _invoiceRepo.Setup(r => r.GetByIdAsync(It.Is<Guid>(id => id != waybillId)))
            .ReturnsAsync(() => captured);

        var result = await CreateService().CreateInvoiceFromWaybillAsync(waybillId);

        Assert.NotNull(captured);
        Assert.Equal(InvoiceType.Purchase, captured!.Type);
        Assert.Equal(DocumentKind.Invoice, captured.DocumentKind);
        Assert.Equal(InvoiceStatus.Issued, captured.Status);
        Assert.StartsWith("ALS-", captured.InvoiceNumber);
        Assert.Equal("TED-IRS-9", captured.ExternalInvoiceNumber);
        Assert.Equal(waybillId, captured.SourceWaybillId);
        Assert.Null(captured.Lines.First().StockMovementId);
        Assert.Equal(240, result.GrandTotal);
    }

    [Fact]
    public async Task CreateInvoiceFromWaybillAsync_NotIssued_Throws()
    {
        var waybillId = Guid.NewGuid();
        _invoiceRepo.Setup(r => r.GetByIdAsync(waybillId)).ReturnsAsync(new Invoice
        {
            Id = waybillId,
            Type = InvoiceType.Sales,
            DocumentKind = DocumentKind.Waybill,
            Status = InvoiceStatus.PendingWarehouse
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateInvoiceFromWaybillAsync(waybillId));
    }

    [Fact]
    public async Task DeleteAsync_WaybillWithBillingInvoice_Throws()
    {
        var waybillId = Guid.NewGuid();
        _invoiceRepo.Setup(r => r.GetByIdAsync(waybillId)).ReturnsAsync(new Invoice
        {
            Id = waybillId,
            DocumentKind = DocumentKind.Waybill,
            Status = InvoiceStatus.Issued
        });
        _invoiceRepo.Setup(r => r.GetBySourceWaybillIdAsync(waybillId))
            .ReturnsAsync(new Invoice { Id = Guid.NewGuid(), SourceWaybillId = waybillId });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(waybillId));
        _unitOfWork.Verify(u => u.BeginTransactionAsync(default), Times.Never);
    }
}
