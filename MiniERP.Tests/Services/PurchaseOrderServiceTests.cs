using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.PurchaseOrder;
using MiniERP.Application.DTOs.TradeDocument;
using MiniERP.Application.DTOs.Warehouse;
using MiniERP.Application.Services;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class PurchaseOrderServiceTests
{
    private readonly Mock<IPurchaseOrderRepository> _orderRepo = new();
    private readonly Mock<ICustomerRepository> _customerRepo = new();
    private readonly Mock<IProductRepository> _productRepo = new();
    private readonly Mock<ITradeDocumentService> _tradeDoc = new();
    private readonly Mock<IDocumentNumberService> _docNumbers = new();
    private readonly Mock<IAuditService> _audit = new();
    private readonly Mock<IWarehouseService> _warehouses = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Guid _warehouseId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private PurchaseOrderService CreateService()
    {
        _docNumbers.Setup(d => d.NextAsync(It.IsAny<string>()))
            .ReturnsAsync((string t) => $"{t}-2026-000001");
        _audit.Setup(a => a.LogAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<string?>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        _warehouses.Setup(w => w.ResolveWarehouseIdAsync(It.IsAny<Guid?>())).ReturnsAsync(_warehouseId);
        _warehouses.Setup(w => w.GetByIdAsync(_warehouseId)).ReturnsAsync(new WarehouseDto
        {
            Id = _warehouseId,
            Code = "ANA",
            Name = "Ana Depo",
            IsDefault = true,
            IsActive = true
        });
        return new(
            _orderRepo.Object,
            _customerRepo.Object,
            _productRepo.Object,
            _tradeDoc.Object,
            _docNumbers.Object,
            _audit.Object,
            _warehouses.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task CreateAsync_Draft_Succeeds()
    {
        var supplierId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var supplier = new Customer { Id = supplierId, Name = "Tedarikçi", Type = CustomerType.Supplier };
        var product = new Product { Id = productId, Name = "Hammadde", Sku = "H-1" };

        _customerRepo.Setup(r => r.GetByIdAsync(supplierId)).ReturnsAsync(supplier);
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        PurchaseOrder? saved = null;
        _orderRepo.Setup(r => r.AddAsync(It.IsAny<PurchaseOrder>()))
            .Callback<PurchaseOrder>(o =>
            {
                saved = o;
                o.Supplier = supplier;
                o.Lines.First().Product = product;
            })
            .Returns(Task.CompletedTask);
        _orderRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync(() => saved!);

        var result = await CreateService().CreateAsync(new CreatePurchaseOrderDto
        {
            SupplierId = supplierId,
            Lines = [new UpsertPurchaseOrderLineDto { ProductId = productId, Quantity = 10, UnitPrice = 5 }]
        });

        Assert.Equal(PurchaseOrderStatus.Draft, saved!.Status);
        Assert.StartsWith("ASP-", saved.OrderNumber);
        Assert.Equal(10, result.Lines.Single().Quantity);
    }

    [Fact]
    public async Task ConfirmAsync_Draft_BecomesConfirmed()
    {
        var orderId = Guid.NewGuid();
        var order = new PurchaseOrder
        {
            Id = orderId,
            OrderNumber = "ASP-1",
            Status = PurchaseOrderStatus.Draft,
            Lines = { new PurchaseOrderLine { ProductId = Guid.NewGuid(), Quantity = 2, UnitPrice = 1 } },
            Supplier = new Customer { Name = "T", Type = CustomerType.Supplier }
        };
        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var result = await CreateService().ConfirmAsync(orderId);

        Assert.Equal(PurchaseOrderStatus.Confirmed, result.Status);
        Assert.Equal(_warehouseId, order.WarehouseId);
    }

    [Fact]
    public async Task ReceiveAsync_Partial_SetsPartiallyReceived()
    {
        var orderId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var invoiceId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "H", Sku = "H1" };
        var order = new PurchaseOrder
        {
            Id = orderId,
            OrderNumber = "ASP-TEST",
            SupplierId = Guid.NewGuid(),
            Status = PurchaseOrderStatus.Confirmed,
            WarehouseId = _warehouseId,
            Supplier = new Customer { Name = "T", Type = CustomerType.Supplier },
            Lines =
            {
                new PurchaseOrderLine { ProductId = productId, Quantity = 10, UnitPrice = 2, Product = product }
            }
        };

        _orderRepo.SetupSequence(r => r.GetByIdAsync(orderId))
            .ReturnsAsync(order)
            .ReturnsAsync(() =>
            {
                order.LastReceivedInvoice = new Invoice { Id = invoiceId, InvoiceNumber = "AIR-1" };
                return order;
            });

        _tradeDoc.Setup(t => t.CreatePurchaseDocumentAsync(It.IsAny<CreatePurchaseDocumentDto>()))
            .ReturnsAsync(new TradeDocumentDto
            {
                InvoiceId = invoiceId,
                InvoiceNumber = "AIR-1",
                DocumentKind = DocumentKind.Waybill
            });
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var result = await CreateService().ReceiveAsync(orderId, new ReceivePurchaseOrderDto
        {
            Lines = [new ReceivePurchaseOrderLineDto { ProductId = productId, Quantity = 4 }]
        });

        Assert.Equal(PurchaseOrderStatus.PartiallyReceived, order.Status);
        Assert.Equal(4, order.Lines.Single().ReceivedQuantity);
        Assert.Equal(PurchaseOrderStatus.PartiallyReceived, result.Status);
        _tradeDoc.Verify(t => t.CreatePurchaseDocumentAsync(It.Is<CreatePurchaseDocumentDto>(d =>
            d.DocumentKind == DocumentKind.Waybill
            && d.Lines.Count == 1
            && d.Lines[0].Quantity == 4)), Times.Once);
    }

    [Fact]
    public async Task ReceiveAsync_FullRemaining_SetsReceived()
    {
        var orderId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var invoiceId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "H", Sku = "H1" };
        var order = new PurchaseOrder
        {
            Id = orderId,
            OrderNumber = "ASP-FULL",
            SupplierId = Guid.NewGuid(),
            Status = PurchaseOrderStatus.Confirmed,
            Supplier = new Customer { Name = "T", Type = CustomerType.Supplier },
            Lines =
            {
                new PurchaseOrderLine { ProductId = productId, Quantity = 5, UnitPrice = 1, Product = product }
            }
        };

        _orderRepo.SetupSequence(r => r.GetByIdAsync(orderId))
            .ReturnsAsync(order)
            .ReturnsAsync(() =>
            {
                order.LastReceivedInvoice = new Invoice { Id = invoiceId, InvoiceNumber = "AIR-2" };
                return order;
            });
        _tradeDoc.Setup(t => t.CreatePurchaseDocumentAsync(It.IsAny<CreatePurchaseDocumentDto>()))
            .ReturnsAsync(new TradeDocumentDto { InvoiceId = invoiceId, InvoiceNumber = "AIR-2" });
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var result = await CreateService().ReceiveAsync(orderId, new ReceivePurchaseOrderDto());

        Assert.Equal(5, order.Lines.Single().ReceivedQuantity);
        Assert.Equal(PurchaseOrderStatus.Received, result.Status);
    }

    [Fact]
    public async Task CancelAsync_AfterPartialReceive_Throws()
    {
        var orderId = Guid.NewGuid();
        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(new PurchaseOrder
        {
            Id = orderId,
            Status = PurchaseOrderStatus.PartiallyReceived,
            Lines = { new PurchaseOrderLine { Quantity = 10, ReceivedQuantity = 3 } }
        });

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().CancelAsync(orderId));
    }

    [Fact]
    public async Task CreateAsync_NonSupplier_Throws()
    {
        var supplierId = Guid.NewGuid();
        _customerRepo.Setup(r => r.GetByIdAsync(supplierId)).ReturnsAsync(new Customer
        {
            Id = supplierId,
            Type = CustomerType.Customer
        });

        await Assert.ThrowsAsync<BusinessRuleException>(() => CreateService().CreateAsync(new CreatePurchaseOrderDto
        {
            SupplierId = supplierId,
            Lines = [new UpsertPurchaseOrderLineDto { ProductId = Guid.NewGuid(), Quantity = 1, UnitPrice = 1 }]
        }));
    }
}
