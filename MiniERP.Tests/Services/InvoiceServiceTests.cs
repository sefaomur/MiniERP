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
        _salesOrderRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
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
    public async Task ApproveWarehouseAsync_ShortReceipt_AdjustsLineAndKeepsOrderOpen()
    {
        var invoiceId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Ürün", CurrentStock = 0 };
        var line = new InvoiceLine
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            ProductName = "Ürün",
            Quantity = 10,
            UnitPrice = 100,
            TaxAmount = 200,
            LineTotal = 1200,
            Taxes =
            {
                new InvoiceLineTax
                {
                    TaxName = "KDV",
                    CalculationType = TaxCalculationType.Percentage,
                    AppliedValue = 20,
                    TaxAmount = 200
                }
            }
        };
        var invoice = new Invoice
        {
            Id = invoiceId,
            Status = InvoiceStatus.PendingWarehouse,
            Type = InvoiceType.Purchase,
            DocumentKind = DocumentKind.Waybill,
            SourcePurchaseOrderId = orderId,
            SubTotal = 1000,
            TaxTotal = 200,
            GrandTotal = 1200,
            Lines = { line }
        };
        var order = new PurchaseOrder
        {
            Id = orderId,
            Lines =
            {
                new PurchaseOrderLine { ProductId = productId, Quantity = 10, ShippedQuantity = 10 }
            }
        };

        _invoiceRepo.Setup(r => r.GetByIdAsync(invoiceId)).ReturnsAsync(invoice);
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var service = CreateService();
        _purchaseOrderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);

        await service.ApproveWarehouseAsync(invoiceId, new ApproveWarehouseDto
        {
            LineLots = [new ApproveWarehouseLineLotDto { InvoiceLineId = line.Id, AcceptedQuantity = 7 }],
            DiscrepancyNote = "3 adet hasarlı geldi"
        });

        Assert.Equal(7, line.Quantity);
        Assert.Equal(140, line.TaxAmount);
        Assert.Equal(840, line.LineTotal);
        Assert.Equal(840, invoice.GrandTotal);
        Assert.Equal(7, product.CurrentStock);

        var orderLine = order.Lines.First();
        Assert.Equal(7, orderLine.ReceivedQuantity);
        Assert.Equal(7, orderLine.ShippedQuantity);
        Assert.Equal(3, orderLine.RemainingQuantity);
        Assert.Equal(0, orderLine.PendingWarehouseQuantity);
    }

    [Fact]
    public async Task ApproveWarehouseAsync_DiscrepancyWithoutNote_Throws()
    {
        var invoiceId = Guid.NewGuid();
        var line = new InvoiceLine
        {
            Id = Guid.NewGuid(),
            ProductId = Guid.NewGuid(),
            ProductName = "Ürün",
            Quantity = 5,
            UnitPrice = 10
        };
        var invoice = new Invoice
        {
            Id = invoiceId,
            Status = InvoiceStatus.PendingWarehouse,
            Type = InvoiceType.Purchase,
            Lines = { line }
        };

        _invoiceRepo.Setup(r => r.GetByIdAsync(invoiceId)).ReturnsAsync(invoice);

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.ApproveWarehouseAsync(invoiceId,
            new ApproveWarehouseDto
            {
                LineLots = [new ApproveWarehouseLineLotDto { InvoiceLineId = line.Id, AcceptedQuantity = 4 }]
            }));
    }

    [Fact]
    public async Task ApproveWarehouseAsync_OverReceiptBeyondOrder_Throws()
    {
        var invoiceId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var line = new InvoiceLine
        {
            Id = Guid.NewGuid(),
            ProductId = productId,
            ProductName = "Ürün",
            Quantity = 10,
            UnitPrice = 100
        };
        var invoice = new Invoice
        {
            Id = invoiceId,
            Status = InvoiceStatus.PendingWarehouse,
            Type = InvoiceType.Purchase,
            SourcePurchaseOrderId = orderId,
            Lines = { line }
        };
        var order = new PurchaseOrder
        {
            Id = orderId,
            Lines =
            {
                new PurchaseOrderLine { ProductId = productId, Quantity = 10, ShippedQuantity = 10 }
            }
        };

        _invoiceRepo.Setup(r => r.GetByIdAsync(invoiceId)).ReturnsAsync(invoice);
        _productRepo.Setup(r => r.GetByIdAsync(productId))
            .ReturnsAsync(new Product { Id = productId, Name = "Ürün" });
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var service = CreateService();
        _purchaseOrderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.ApproveWarehouseAsync(invoiceId,
            new ApproveWarehouseDto
            {
                LineLots = [new ApproveWarehouseLineLotDto { InvoiceLineId = line.Id, AcceptedQuantity = 12 }],
                DiscrepancyNote = "Fazla geldi"
            }));
    }

    [Fact]
    public async Task RejectWarehouseAsync_ReopensPurchaseOrderWithoutStock()
    {
        var invoiceId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var invoice = new Invoice
        {
            Id = invoiceId,
            Status = InvoiceStatus.PendingWarehouse,
            Type = InvoiceType.Purchase,
            DocumentKind = DocumentKind.Waybill,
            SourcePurchaseOrderId = orderId,
            Lines =
            {
                new InvoiceLine { ProductId = productId, ProductName = "Ürün", Quantity = 4, UnitPrice = 10 }
            }
        };
        var order = new PurchaseOrder
        {
            Id = orderId,
            LastReceivedInvoiceId = invoiceId,
            Lines =
            {
                new PurchaseOrderLine { ProductId = productId, Quantity = 4, ShippedQuantity = 4 }
            }
        };

        _invoiceRepo.Setup(r => r.GetByIdAsync(invoiceId)).ReturnsAsync(invoice);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var service = CreateService();
        _purchaseOrderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);

        var result = await service.RejectWarehouseAsync(invoiceId, new RejectWarehouseDto { Reason = "Hasarlı" });

        Assert.Equal(InvoiceStatus.Rejected, invoice.Status);
        Assert.Equal(InvoiceStatus.Rejected, result.Status);
        Assert.Equal("Hasarlı", invoice.CancellationReason);
        Assert.Equal(0, order.Lines.First().ShippedQuantity);
        Assert.Equal(0, order.Lines.First().ReceivedQuantity);
        Assert.Equal(4, order.Lines.First().RemainingQuantity);
        Assert.Null(order.LastReceivedInvoiceId);
        _movementRepo.Verify(r => r.AddAsync(It.IsAny<StockMovement>()), Times.Never);
    }

    [Fact]
    public async Task RejectWarehouseAsync_NotPending_Throws()
    {
        var invoiceId = Guid.NewGuid();
        _invoiceRepo.Setup(r => r.GetByIdAsync(invoiceId)).ReturnsAsync(new Invoice
        {
            Id = invoiceId,
            Status = InvoiceStatus.Issued
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.RejectWarehouseAsync(invoiceId, new RejectWarehouseDto { Reason = "Hasarlı" }));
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
    public async Task DeleteAsync_IssuedInvoice_ThrowsAndDirectsToCancel()
    {
        var invoiceId = Guid.NewGuid();
        _invoiceRepo.Setup(r => r.GetByIdAsync(invoiceId)).ReturnsAsync(new Invoice
        {
            Id = invoiceId,
            Status = InvoiceStatus.Issued,
            DocumentKind = DocumentKind.Invoice,
            Lines = { new InvoiceLine { StockMovementId = Guid.NewGuid(), Quantity = 4 } }
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(invoiceId));
        _invoiceRepo.Verify(r => r.Delete(It.IsAny<Invoice>()), Times.Never);
        _unitOfWork.Verify(u => u.BeginTransactionAsync(default), Times.Never);
    }

    [Fact]
    public async Task CancelAsync_ReversesStockWithCounterMovementAndKeepsOriginal()
    {
        var invoiceId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var movementId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Ürün", CurrentStock = 10 };
        var movement = new StockMovement
        {
            Id = movementId,
            ProductId = productId,
            WarehouseId = Guid.NewGuid(),
            Type = StockMovementType.Entry,
            Category = StockMovementCategory.Purchase,
            Quantity = 4,
            UnitPrice = 25
        };
        var invoice = new Invoice
        {
            Id = invoiceId,
            InvoiceNumber = "AF-1",
            Type = InvoiceType.Purchase,
            Status = InvoiceStatus.Issued,
            DocumentKind = DocumentKind.Invoice,
            Lines =
            {
                new InvoiceLine { StockMovementId = movementId, ProductId = productId, Quantity = 4 }
            }
        };

        StockMovement? counter = null;
        _invoiceRepo.Setup(r => r.GetByIdAsync(invoiceId)).ReturnsAsync(invoice);
        _movementRepo.Setup(r => r.GetByIdAsync(movementId)).ReturnsAsync(movement);
        _movementRepo.Setup(r => r.AddAsync(It.IsAny<StockMovement>()))
            .Callback<StockMovement>(m => counter = m)
            .Returns(Task.CompletedTask);
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var result = await CreateService().CancelAsync(invoiceId, new CancelInvoiceDto { Reason = "Yanlış cari" });

        Assert.Equal(6, product.CurrentStock);
        Assert.Equal(InvoiceStatus.Cancelled, invoice.Status);
        Assert.Equal(InvoiceStatus.Cancelled, result.Status);
        Assert.Equal("Yanlış cari", invoice.CancellationReason);
        Assert.NotNull(invoice.CancelledAt);

        // Özgün hareket silinmez; karşı hareket üretilir.
        _movementRepo.Verify(r => r.Delete(It.IsAny<StockMovement>()), Times.Never);
        _invoiceRepo.Verify(r => r.Delete(It.IsAny<Invoice>()), Times.Never);
        Assert.NotNull(counter);
        Assert.Equal(StockMovementType.Issue, counter!.Type);
        Assert.Equal(StockMovementCategory.PurchaseReturn, counter.Category);
        Assert.Equal(movementId, counter.ReversalOfStockMovementId);
        Assert.Equal(4, counter.Quantity);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(default), Times.Once);
    }

    [Fact]
    public async Task CancelAsync_WithoutReason_Throws()
    {
        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CancelAsync(Guid.NewGuid(), new CancelInvoiceDto { Reason = "  " }));
    }

    [Fact]
    public async Task CancelAsync_AllocatedPayment_Throws()
    {
        var invoiceId = Guid.NewGuid();
        _invoiceRepo.Setup(r => r.GetByIdAsync(invoiceId)).ReturnsAsync(new Invoice
        {
            Id = invoiceId,
            Status = InvoiceStatus.Paid,
            PaidAmount = 100,
            GrandTotal = 100,
            DocumentKind = DocumentKind.Invoice
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CancelAsync(invoiceId, new CancelInvoiceDto { Reason = "Hata" }));
        _unitOfWork.Verify(u => u.BeginTransactionAsync(default), Times.Never);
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

        var result = await CreateService().CreateInvoiceFromWaybillAsync(
            waybillId,
            new CreateInvoiceFromWaybillDto { ExternalInvoiceNumber = "TED-FAT-123" });

        Assert.NotNull(captured);
        Assert.Equal(InvoiceType.Purchase, captured!.Type);
        Assert.Equal(DocumentKind.Invoice, captured.DocumentKind);
        Assert.Equal(InvoiceStatus.Issued, captured.Status);
        Assert.StartsWith("ALS-", captured.InvoiceNumber);
        // İrsaliye numarasından türetilmez; tedarikçinin gerçek fatura numarası kullanılır.
        Assert.Equal("TED-FAT-123", captured.ExternalInvoiceNumber);
        Assert.Equal(waybillId, captured.SourceWaybillId);
        Assert.Null(captured.Lines.First().StockMovementId);
        Assert.Equal(240, result.GrandTotal);
        Assert.Equal(ThreeWayMatchStatus.NotApplicable, captured.MatchStatus);
    }

    [Fact]
    public async Task CreateInvoiceFromWaybillAsync_PurchaseWithPo_MatchedWhenPricesAlign()
    {
        var waybillId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var lineId = Guid.NewGuid();
        var poId = Guid.NewGuid();
        var order = new PurchaseOrder
        {
            Id = poId,
            OrderNumber = "SAS-9",
            Lines =
            {
                new PurchaseOrderLine { ProductId = productId, Quantity = 4, UnitPrice = 50m }
            }
        };
        var waybill = new Invoice
        {
            Id = waybillId,
            InvoiceNumber = "AIR-M",
            CustomerId = Guid.NewGuid(),
            Type = InvoiceType.Purchase,
            DocumentKind = DocumentKind.Waybill,
            Status = InvoiceStatus.Issued,
            SourcePurchaseOrderId = poId,
            Lines =
            {
                new InvoiceLine
                {
                    Id = lineId,
                    ProductId = productId,
                    ProductName = "Hammadde",
                    Quantity = 4,
                    UnitPrice = 50m,
                    TaxAmount = 0,
                    LineTotal = 200
                }
            }
        };

        _invoiceRepo.Setup(r => r.GetByIdAsync(waybillId)).ReturnsAsync(waybill);
        _invoiceRepo.Setup(r => r.GetBySourceWaybillIdAsync(waybillId)).ReturnsAsync((Invoice?)null);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        Invoice? captured = null;
        _invoiceRepo.Setup(r => r.AddAsync(It.IsAny<Invoice>()))
            .Callback<Invoice>(i => { captured = i; i.Id = Guid.NewGuid(); })
            .Returns(Task.CompletedTask);
        _invoiceRepo.Setup(r => r.GetByIdAsync(It.Is<Guid>(id => id != waybillId)))
            .ReturnsAsync(() => captured);

        var service = CreateService();
        _purchaseOrderRepo.Setup(r => r.GetByIdAsync(poId)).ReturnsAsync(order);

        await service.CreateInvoiceFromWaybillAsync(
            waybillId,
            new CreateInvoiceFromWaybillDto { ExternalInvoiceNumber = "TED-OK" });

        Assert.Equal(ThreeWayMatchStatus.Matched, captured!.MatchStatus);
        Assert.Equal(50m, captured.Lines.First().OrderedUnitPrice);
        Assert.Equal(poId, captured.SourcePurchaseOrderId);
    }

    [Fact]
    public async Task CreateInvoiceFromWaybillAsync_PriceVarianceWithoutReason_Throws()
    {
        var waybillId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var lineId = Guid.NewGuid();
        var poId = Guid.NewGuid();
        _invoiceRepo.Setup(r => r.GetByIdAsync(waybillId)).ReturnsAsync(new Invoice
        {
            Id = waybillId,
            CustomerId = Guid.NewGuid(),
            Type = InvoiceType.Purchase,
            DocumentKind = DocumentKind.Waybill,
            Status = InvoiceStatus.Issued,
            SourcePurchaseOrderId = poId,
            Lines =
            {
                new InvoiceLine
                {
                    Id = lineId,
                    ProductId = productId,
                    ProductName = "Hammadde",
                    Quantity = 4,
                    UnitPrice = 50m
                }
            }
        });
        _invoiceRepo.Setup(r => r.GetBySourceWaybillIdAsync(waybillId)).ReturnsAsync((Invoice?)null);

        var service = CreateService();
        _purchaseOrderRepo.Setup(r => r.GetByIdAsync(poId)).ReturnsAsync(new PurchaseOrder
        {
            Id = poId,
            Lines = { new PurchaseOrderLine { ProductId = productId, Quantity = 4, UnitPrice = 50m } }
        });

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CreateInvoiceFromWaybillAsync(waybillId, new CreateInvoiceFromWaybillDto
            {
                ExternalInvoiceNumber = "TED-VAR",
                Lines =
                {
                    new SupplierInvoiceLineDto { InvoiceLineId = lineId, Quantity = 4, UnitPrice = 55m }
                }
            }));
    }

    [Fact]
    public async Task CreateInvoiceFromWaybillAsync_PriceVarianceWithReason_Accepted()
    {
        var waybillId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var lineId = Guid.NewGuid();
        var poId = Guid.NewGuid();
        var waybill = new Invoice
        {
            Id = waybillId,
            CustomerId = Guid.NewGuid(),
            Type = InvoiceType.Purchase,
            DocumentKind = DocumentKind.Waybill,
            Status = InvoiceStatus.Issued,
            SourcePurchaseOrderId = poId,
            Lines =
            {
                new InvoiceLine
                {
                    Id = lineId,
                    ProductId = productId,
                    ProductName = "Hammadde",
                    Quantity = 4,
                    UnitPrice = 50m,
                    TaxAmount = 0,
                    LineTotal = 200,
                    Taxes =
                    {
                        new InvoiceLineTax
                        {
                            TaxDefinitionId = Guid.NewGuid(),
                            TaxName = "KDV",
                            TaxCode = "KDV20",
                            CalculationType = TaxCalculationType.Percentage,
                            AppliedValue = 20,
                            TaxAmount = 40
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
            .Callback<Invoice>(i => { captured = i; i.Id = Guid.NewGuid(); })
            .Returns(Task.CompletedTask);
        _invoiceRepo.Setup(r => r.GetByIdAsync(It.Is<Guid>(id => id != waybillId)))
            .ReturnsAsync(() => captured);

        var service = CreateService();
        _purchaseOrderRepo.Setup(r => r.GetByIdAsync(poId)).ReturnsAsync(new PurchaseOrder
        {
            Id = poId,
            Lines = { new PurchaseOrderLine { ProductId = productId, Quantity = 4, UnitPrice = 50m } }
        });

        await service.CreateInvoiceFromWaybillAsync(waybillId, new CreateInvoiceFromWaybillDto
        {
            ExternalInvoiceNumber = "TED-VAR",
            MatchOverrideReason = "Kur farkı / tedarikçi güncel fiyat listesi",
            Lines =
            {
                new SupplierInvoiceLineDto { InvoiceLineId = lineId, Quantity = 4, UnitPrice = 55m }
            }
        });

        Assert.Equal(ThreeWayMatchStatus.PriceVarianceAccepted, captured!.MatchStatus);
        Assert.Equal("Kur farkı / tedarikçi güncel fiyat listesi", captured.MatchOverrideReason);
        Assert.Equal(55m, captured.Lines.First().UnitPrice);
        Assert.Equal(50m, captured.Lines.First().OrderedUnitPrice);
    }

    [Fact]
    public async Task CreateInvoiceFromWaybillAsync_QuantityMismatch_Throws()
    {
        var waybillId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var lineId = Guid.NewGuid();
        var poId = Guid.NewGuid();
        _invoiceRepo.Setup(r => r.GetByIdAsync(waybillId)).ReturnsAsync(new Invoice
        {
            Id = waybillId,
            CustomerId = Guid.NewGuid(),
            Type = InvoiceType.Purchase,
            DocumentKind = DocumentKind.Waybill,
            Status = InvoiceStatus.Issued,
            SourcePurchaseOrderId = poId,
            Lines =
            {
                new InvoiceLine
                {
                    Id = lineId,
                    ProductId = productId,
                    ProductName = "Hammadde",
                    Quantity = 4,
                    UnitPrice = 50m
                }
            }
        });
        _invoiceRepo.Setup(r => r.GetBySourceWaybillIdAsync(waybillId)).ReturnsAsync((Invoice?)null);

        var service = CreateService();
        _purchaseOrderRepo.Setup(r => r.GetByIdAsync(poId)).ReturnsAsync(new PurchaseOrder
        {
            Id = poId,
            Lines = { new PurchaseOrderLine { ProductId = productId, Quantity = 4, UnitPrice = 50m } }
        });

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CreateInvoiceFromWaybillAsync(waybillId, new CreateInvoiceFromWaybillDto
            {
                ExternalInvoiceNumber = "TED-QTY",
                MatchOverrideReason = "fazla fatura",
                Lines =
                {
                    new SupplierInvoiceLineDto { InvoiceLineId = lineId, Quantity = 5, UnitPrice = 50m }
                }
            }));
    }

    [Fact]
    public async Task CreateInvoiceFromWaybillAsync_PurchaseWithoutSupplierInvoiceNumber_Throws()
    {
        var waybillId = Guid.NewGuid();
        _invoiceRepo.Setup(r => r.GetByIdAsync(waybillId)).ReturnsAsync(new Invoice
        {
            Id = waybillId,
            Type = InvoiceType.Purchase,
            DocumentKind = DocumentKind.Waybill,
            Status = InvoiceStatus.Issued,
            ExternalInvoiceNumber = "TED-IRS-9",
            Lines = { new InvoiceLine { ProductId = Guid.NewGuid(), Quantity = 1 } }
        });
        _invoiceRepo.Setup(r => r.GetBySourceWaybillIdAsync(waybillId)).ReturnsAsync((Invoice?)null);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            CreateService().CreateInvoiceFromWaybillAsync(waybillId, new CreateInvoiceFromWaybillDto()));
        _invoiceRepo.Verify(r => r.AddAsync(It.IsAny<Invoice>()), Times.Never);
    }

    [Fact]
    public async Task CreateInvoiceFromWaybillAsync_DuplicateSupplierInvoiceNumber_Throws()
    {
        var waybillId = Guid.NewGuid();
        var supplierId = Guid.NewGuid();
        _invoiceRepo.Setup(r => r.GetByIdAsync(waybillId)).ReturnsAsync(new Invoice
        {
            Id = waybillId,
            CustomerId = supplierId,
            Type = InvoiceType.Purchase,
            DocumentKind = DocumentKind.Waybill,
            Status = InvoiceStatus.Issued,
            Lines = { new InvoiceLine { ProductId = Guid.NewGuid(), Quantity = 1 } }
        });
        _invoiceRepo.Setup(r => r.GetBySourceWaybillIdAsync(waybillId)).ReturnsAsync((Invoice?)null);

        var service = CreateService();
        _invoiceRepo.Setup(r => r.ExternalNumberExistsAsync(supplierId, "TED-FAT-1", DocumentKind.Invoice))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateInvoiceFromWaybillAsync(
                waybillId,
                new CreateInvoiceFromWaybillDto { ExternalInvoiceNumber = "TED-FAT-1" }));
        _invoiceRepo.Verify(r => r.AddAsync(It.IsAny<Invoice>()), Times.Never);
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
    public async Task CancelAsync_WaybillWithBillingInvoice_Throws()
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
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.CancelAsync(waybillId, new CancelInvoiceDto { Reason = "Hata" }));
        _unitOfWork.Verify(u => u.BeginTransactionAsync(default), Times.Never);
    }
}
