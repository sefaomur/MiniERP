using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.SalesOrder;
using MiniERP.Application.DTOs.TradeDocument;
using MiniERP.Application.DTOs.Warehouse;
using MiniERP.Application.Services;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;
using Moq;

namespace MiniERP.Tests.Services;

public class SalesOrderServiceTests
{
    private readonly Mock<ISalesOrderRepository> _orderRepo = new();
    private readonly Mock<ICustomerRepository> _customerRepo = new();
    private readonly Mock<IProductRepository> _productRepo = new();
    private readonly Mock<IBomRepository> _bomRepo = new();
    private readonly Mock<IProductStockRepository> _stockRepo = new();
    private readonly Mock<ITradeDocumentService> _tradeDoc = new();
    private readonly Mock<IDocumentNumberService> _docNumbers = new();
    private readonly Mock<IAuditService> _audit = new();
    private readonly Mock<IWarehouseService> _warehouses = new();
    private readonly Mock<ILotStockService> _lotStock = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Guid _warehouseId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private SalesOrderService CreateService()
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
        _lotStock.Setup(l => l.ReserveAsync(It.IsAny<Product>(), It.IsAny<Guid>(), It.IsAny<int>()))
            .Returns(Task.CompletedTask);
        _lotStock.Setup(l => l.ReleaseAsync(It.IsAny<Product>(), It.IsAny<Guid>(), It.IsAny<int>()))
            .Returns(Task.CompletedTask);
        return new(
            _orderRepo.Object,
            _customerRepo.Object,
            _productRepo.Object,
            _bomRepo.Object,
            _stockRepo.Object,
            _tradeDoc.Object,
            _docNumbers.Object,
            _audit.Object,
            _warehouses.Object,
            _lotStock.Object,
            _unitOfWork.Object);
    }

    [Fact]
    public async Task CreateAsync_DraftOrder_Succeeds()
    {
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var customer = new Customer { Id = customerId, Name = "Müşteri" };
        var product = new Product { Id = productId, Name = "Ürün", Sku = "U-1", CurrentStock = 10 };

        _customerRepo.Setup(r => r.GetByIdAsync(customerId)).ReturnsAsync(customer);
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        SalesOrder? saved = null;
        _orderRepo.Setup(r => r.AddAsync(It.IsAny<SalesOrder>()))
            .Callback<SalesOrder>(o =>
            {
                saved = o;
                o.Customer = customer;
                o.Lines.First().Product = product;
            })
            .Returns(Task.CompletedTask);

        _orderRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(() => saved!);

        var service = CreateService();
        var result = await service.CreateAsync(new CreateSalesOrderDto
        {
            CustomerId = customerId,
            Lines = [new UpsertSalesOrderLineDto { ProductId = productId, Quantity = 2, UnitPrice = 100 }]
        });

        Assert.Equal(SalesOrderStatus.Draft, saved!.Status);
        Assert.StartsWith("SIP-", saved.OrderNumber);
        Assert.Equal(2, result.Lines.Single().Quantity);
        Assert.Equal(200, result.Lines.Single().LineTotal);
    }

    [Fact]
    public async Task ConfirmAsync_Draft_ReservesAndConfirms()
    {
        var orderId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Ürün", Sku = "U-1" };
        var order = new SalesOrder
        {
            Id = orderId,
            OrderNumber = "SIP-1",
            Status = SalesOrderStatus.Draft,
            Lines = { new SalesOrderLine { ProductId = productId, Quantity = 4, UnitPrice = 10, Product = product } },
            Customer = new Customer { Name = "A" }
        };
        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var service = CreateService();
        var result = await service.ConfirmAsync(orderId);

        Assert.Equal(SalesOrderStatus.Confirmed, result.Status);
        Assert.Equal(_warehouseId, order.WarehouseId);
        Assert.Equal(4, order.Lines.Single().ReservedQuantity);
        _lotStock.Verify(l => l.ReserveAsync(product, _warehouseId, 4), Times.Once);
        _unitOfWork.Verify(u => u.CommitTransactionAsync(default), Times.Once);
    }

    [Fact]
    public async Task ConfirmAsync_InsufficientAtp_Throws()
    {
        var orderId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Ürün" };
        var order = new SalesOrder
        {
            Id = orderId,
            Status = SalesOrderStatus.Draft,
            Lines = { new SalesOrderLine { ProductId = productId, Quantity = 5, UnitPrice = 1 } }
        };
        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);

        var service = CreateService();
        _lotStock.Setup(l => l.ReserveAsync(product, _warehouseId, 5))
            .ThrowsAsync(new BusinessRuleException("Yetersiz ATP"));

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.ConfirmAsync(orderId));
        _unitOfWork.Verify(u => u.RollbackTransactionAsync(default), Times.Once);
    }

    [Fact]
    public async Task CancelAsync_Confirmed_ReleasesReservation()
    {
        var orderId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Ürün" };
        var order = new SalesOrder
        {
            Id = orderId,
            Status = SalesOrderStatus.Confirmed,
            WarehouseId = _warehouseId,
            Lines =
            {
                new SalesOrderLine
                {
                    ProductId = productId,
                    Quantity = 3,
                    ReservedQuantity = 3,
                    Product = product
                }
            },
            Customer = new Customer { Name = "A" }
        };
        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(product);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var service = CreateService();
        var result = await service.CancelAsync(orderId);

        Assert.Equal(SalesOrderStatus.Cancelled, result.Status);
        Assert.Equal(0, order.Lines.Single().ReservedQuantity);
        _lotStock.Verify(l => l.ReleaseAsync(product, _warehouseId, 3), Times.Once);
    }

    [Fact]
    public async Task FulfillAsync_Confirmed_CreatesWaybillAndSetsFulfilled()
    {
        var orderId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var invoiceId = Guid.NewGuid();
        var product = new Product { Id = productId, Name = "Ürün", Sku = "U-1" };
        var order = new SalesOrder
        {
            Id = orderId,
            OrderNumber = "SIP-TEST",
            CustomerId = customerId,
            Status = SalesOrderStatus.Confirmed,
            WarehouseId = _warehouseId,
            Customer = new Customer { Id = customerId, Name = "Müşteri" },
            Lines =
            {
                new SalesOrderLine
                {
                    ProductId = productId,
                    Quantity = 3,
                    ReservedQuantity = 3,
                    UnitPrice = 50,
                    Product = product
                }
            }
        };

        _orderRepo.SetupSequence(r => r.GetByIdAsync(orderId))
            .ReturnsAsync(order)
            .ReturnsAsync(() =>
            {
                order.FulfilledInvoice = new Invoice { Id = invoiceId, InvoiceNumber = "SIR-1" };
                return order;
            });

        _tradeDoc.Setup(t => t.CreateSalesDocumentAsync(It.IsAny<CreateSalesDocumentDto>()))
            .ReturnsAsync(new TradeDocumentDto
            {
                InvoiceId = invoiceId,
                InvoiceNumber = "SIR-1",
                DocumentKind = DocumentKind.Waybill,
                CustomerId = customerId
            });

        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var service = CreateService();
        var result = await service.FulfillAsync(orderId);

        Assert.Equal(SalesOrderStatus.Fulfilled, order.Status);
        Assert.Equal(invoiceId, order.FulfilledInvoiceId);
        Assert.Equal(SalesOrderStatus.Fulfilled, result.Status);
        Assert.Equal(3, order.Lines.Single().ReservedQuantity);
        _tradeDoc.Verify(t => t.CreateSalesDocumentAsync(It.Is<CreateSalesDocumentDto>(d =>
            d.DocumentKind == DocumentKind.Waybill
            && d.CustomerId == customerId
            && d.Lines.Count == 1
            && d.Lines[0].Quantity == 3)), Times.Once);
    }

    [Fact]
    public async Task FulfillAsync_SecondCall_Throws()
    {
        var orderId = Guid.NewGuid();
        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(new SalesOrder
        {
            Id = orderId,
            Status = SalesOrderStatus.Fulfilled,
            FulfilledInvoiceId = Guid.NewGuid(),
            Lines = { new SalesOrderLine { Quantity = 1 } }
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.FulfillAsync(orderId));
    }

    [Fact]
    public async Task FulfillAsync_Draft_Throws()
    {
        var orderId = Guid.NewGuid();
        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(new SalesOrder
        {
            Id = orderId,
            Status = SalesOrderStatus.Draft,
            Lines = { new SalesOrderLine { Quantity = 1 } }
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.FulfillAsync(orderId));
    }

    [Fact]
    public async Task GetAvailabilityAsync_SufficientAtp_ShortageZero()
    {
        var orderId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var product = new Product
        {
            Id = productId,
            Name = "Mamül",
            Sku = "M-1",
            CurrentStock = 50,
            ProductType = ProductType.Finished
        };
        var order = new SalesOrder
        {
            Id = orderId,
            WarehouseId = _warehouseId,
            Lines =
            {
                new SalesOrderLine { ProductId = productId, Quantity = 10, Product = product }
            }
        };
        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);
        _bomRepo.Setup(r => r.GetByProductIdAsync(productId)).ReturnsAsync((Bom?)null);
        _stockRepo.Setup(r => r.GetAsync(productId, _warehouseId)).ReturnsAsync(new ProductStock
        {
            ProductId = productId,
            WarehouseId = _warehouseId,
            Quantity = 50,
            ReservedQuantity = 5
        });

        var service = CreateService();
        var result = await service.GetAvailabilityAsync(orderId);

        var line = result.Lines.Single();
        Assert.Equal(0, line.ShortageQty);
        Assert.Equal(45, line.AvailableQty);
        Assert.Equal(SuggestedStockAction.None, line.SuggestedAction);
        Assert.False(line.CanProduce);
    }

    [Fact]
    public async Task GetAvailabilityAsync_ShortageWithBom_PurchaseOrProduce()
    {
        var orderId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var product = new Product
        {
            Id = productId,
            Name = "Mamül",
            Sku = "M-1",
            CurrentStock = 2,
            ProductType = ProductType.Finished
        };
        var order = new SalesOrder
        {
            Id = orderId,
            WarehouseId = _warehouseId,
            Lines =
            {
                new SalesOrderLine { ProductId = productId, Quantity = 10, Product = product }
            }
        };
        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);
        _bomRepo.Setup(r => r.GetByProductIdAsync(productId)).ReturnsAsync(new Bom { ProductId = productId });
        _stockRepo.Setup(r => r.GetAsync(productId, _warehouseId)).ReturnsAsync(new ProductStock
        {
            ProductId = productId,
            WarehouseId = _warehouseId,
            Quantity = 2,
            ReservedQuantity = 0
        });

        var service = CreateService();
        var result = await service.GetAvailabilityAsync(orderId);

        var line = result.Lines.Single();
        Assert.Equal(8, line.ShortageQty);
        Assert.True(line.CanProduce);
        Assert.Equal(SuggestedStockAction.PurchaseOrProduce, line.SuggestedAction);
    }

    [Fact]
    public async Task GetAvailabilityAsync_ShortageWithoutBom_PurchaseOnly()
    {
        var orderId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var product = new Product
        {
            Id = productId,
            Name = "Hammadde",
            Sku = "H-1",
            CurrentStock = 0,
            ProductType = ProductType.RawMaterial
        };
        var order = new SalesOrder
        {
            Id = orderId,
            WarehouseId = _warehouseId,
            Lines =
            {
                new SalesOrderLine { ProductId = productId, Quantity = 5, Product = product }
            }
        };
        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);
        _bomRepo.Setup(r => r.GetByProductIdAsync(productId)).ReturnsAsync((Bom?)null);
        _stockRepo.Setup(r => r.GetAsync(productId, _warehouseId)).ReturnsAsync((ProductStock?)null);

        var service = CreateService();
        var result = await service.GetAvailabilityAsync(orderId);

        var line = result.Lines.Single();
        Assert.Equal(5, line.ShortageQty);
        Assert.False(line.CanProduce);
        Assert.Equal(SuggestedStockAction.Purchase, line.SuggestedAction);
    }

    [Fact]
    public async Task CreateAsync_ParentWithVariants_Throws()
    {
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        _customerRepo.Setup(r => r.GetByIdAsync(customerId)).ReturnsAsync(new Customer { Id = customerId });
        _productRepo.Setup(r => r.GetByIdAsync(productId)).ReturnsAsync(new Product
        {
            Id = productId,
            Name = "Ana",
            Variants = { new Product { Id = Guid.NewGuid(), Name = "Varyant" } }
        });

        var service = CreateService();
        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(new CreateSalesOrderDto
        {
            CustomerId = customerId,
            Lines = [new UpsertSalesOrderLineDto { ProductId = productId, Quantity = 1, UnitPrice = 1 }]
        }));
    }
}
