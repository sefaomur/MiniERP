using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.SalesOrder;
using MiniERP.Application.DTOs.TradeDocument;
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
    private readonly Mock<ITradeDocumentService> _tradeDoc = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    private SalesOrderService CreateService() =>
        new(_orderRepo.Object, _customerRepo.Object, _productRepo.Object, _bomRepo.Object, _tradeDoc.Object, _unitOfWork.Object);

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
    public async Task ConfirmAsync_Draft_BecomesConfirmed()
    {
        var orderId = Guid.NewGuid();
        var order = new SalesOrder
        {
            Id = orderId,
            OrderNumber = "SIP-1",
            Status = SalesOrderStatus.Draft,
            Lines = { new SalesOrderLine { ProductId = Guid.NewGuid(), Quantity = 1, UnitPrice = 10 } },
            Customer = new Customer { Name = "A" }
        };
        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);
        _unitOfWork.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var service = CreateService();
        var result = await service.ConfirmAsync(orderId);

        Assert.Equal(SalesOrderStatus.Confirmed, result.Status);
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
            Customer = new Customer { Id = customerId, Name = "Müşteri" },
            Lines =
            {
                new SalesOrderLine { ProductId = productId, Quantity = 3, UnitPrice = 50, Product = product }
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
    public async Task GetAvailabilityAsync_SufficientStock_ShortageZero()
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
            Lines =
            {
                new SalesOrderLine { ProductId = productId, Quantity = 10, Product = product }
            }
        };
        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);
        _bomRepo.Setup(r => r.GetByProductIdAsync(productId)).ReturnsAsync((Bom?)null);

        var service = CreateService();
        var result = await service.GetAvailabilityAsync(orderId);

        var line = result.Lines.Single();
        Assert.Equal(0, line.ShortageQty);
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
            Lines =
            {
                new SalesOrderLine { ProductId = productId, Quantity = 10, Product = product }
            }
        };
        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);
        _bomRepo.Setup(r => r.GetByProductIdAsync(productId)).ReturnsAsync(new Bom { ProductId = productId });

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
            Lines =
            {
                new SalesOrderLine { ProductId = productId, Quantity = 5, Product = product }
            }
        };
        _orderRepo.Setup(r => r.GetByIdAsync(orderId)).ReturnsAsync(order);
        _bomRepo.Setup(r => r.GetByProductIdAsync(productId)).ReturnsAsync((Bom?)null);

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
