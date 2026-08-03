using Moq;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.Services;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Tests.Services;

public class CustomerAccountServiceTests
{
    private readonly Mock<ICustomerRepository> _customers = new();
    private readonly Mock<IInvoiceRepository> _invoices = new();
    private readonly Mock<IPaymentRepository> _payments = new();
    private readonly Mock<ISalesOrderRepository> _salesOrders = new();
    private readonly Mock<IPurchaseOrderRepository> _purchaseOrders = new();

    private CustomerAccountService CreateService() =>
        new(
            _customers.Object,
            _invoices.Object,
            _payments.Object,
            _salesOrders.Object,
            _purchaseOrders.Object);

    private void SetupEmpty(Guid customerId, CustomerType type = CustomerType.Both)
    {
        _customers.Setup(r => r.GetByIdAsync(customerId)).ReturnsAsync(new Customer
        {
            Id = customerId,
            Name = "ABC",
            Type = type
        });
        _invoices.Setup(r => r.GetDocumentsByCustomerAsync(customerId))
            .ReturnsAsync(Array.Empty<Invoice>());
        _payments.Setup(r => r.GetByCustomerAsync(customerId))
            .ReturnsAsync(Array.Empty<Payment>());
        _salesOrders.Setup(r => r.GetByCustomerAsync(customerId))
            .ReturnsAsync(Array.Empty<SalesOrder>());
        _purchaseOrders.Setup(r => r.GetBySupplierAsync(customerId))
            .ReturnsAsync(Array.Empty<PurchaseOrder>());
    }

    [Fact]
    public async Task GetDetail_SeparatesReceivablePayableAndAdvances()
    {
        var customerId = Guid.NewGuid();
        SetupEmpty(customerId);

        var salesInvoice = Invoice(customerId, InvoiceType.Sales, 10_000m, 6_000m);
        var purchaseInvoice = Invoice(customerId, InvoiceType.Purchase, 7_000m, 2_000m);
        var salesCredit = Invoice(
            customerId,
            InvoiceType.Sales,
            1_000m,
            0,
            DocumentKind.CreditNote);
        _invoices.Setup(r => r.GetDocumentsByCustomerAsync(customerId))
            .ReturnsAsync(new[] { salesInvoice, purchaseInvoice, salesCredit });

        _payments.Setup(r => r.GetByCustomerAsync(customerId)).ReturnsAsync(new[]
        {
            Payment(customerId, PaymentDirection.Incoming, 7_000m, 6_000m, salesInvoice),
            Payment(customerId, PaymentDirection.Outgoing, 2_000m, 2_000m, purchaseInvoice)
        });

        var result = await CreateService().GetDetailAsync(customerId, new DateTime(2026, 7, 30));

        Assert.Equal(2_000m, result.Sales.LedgerBalance);
        Assert.Equal(1_000m, result.Sales.AdvanceAmount);
        Assert.Equal(4_000m, result.Sales.OpenInvoiceBalance);
        Assert.Equal(5_000m, result.Purchase.LedgerBalance);
        Assert.Equal(-3_000m, result.NetPosition);
        Assert.Equal(result.NetPosition, result.Entries.Last().RunningNetPosition);
    }

    [Fact]
    public async Task GetDetail_BuildsOrderInvoiceProgressAndDocumentChain()
    {
        var customerId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        SetupEmpty(customerId, CustomerType.Customer);

        _salesOrders.Setup(r => r.GetByCustomerAsync(customerId)).ReturnsAsync(new[]
        {
            new SalesOrder
            {
                Id = orderId,
                CustomerId = customerId,
                OrderNumber = "SIP-001",
                OrderDate = new DateTime(2026, 7, 1),
                Status = SalesOrderStatus.PartiallyFulfilled,
                Lines = new List<SalesOrderLine>
                {
                    new()
                    {
                        ProductId = productId,
                        Product = new Product { Id = productId, Name = "Ürün", Sku = "URN-1" },
                        Quantity = 100,
                        DeliveredQuantity = 80,
                        UnitPrice = 20m
                    }
                }
            }
        });

        var waybill = Invoice(customerId, InvoiceType.Sales, 1_600m, 0, DocumentKind.Waybill);
        waybill.SourceSalesOrderId = orderId;
        var billing = Invoice(customerId, InvoiceType.Sales, 1_200m, 0);
        billing.SourceSalesOrderId = orderId;
        billing.SourceWaybillId = waybill.Id;
        billing.SourceWaybill = waybill;
        billing.Lines = new List<InvoiceLine>
        {
            new()
            {
                ProductId = productId,
                ProductName = "Ürün",
                Quantity = 60,
                UnitPrice = 20m,
                LineTotal = 1_200m
            }
        };
        _invoices.Setup(r => r.GetDocumentsByCustomerAsync(customerId))
            .ReturnsAsync(new[] { waybill, billing });

        var result = await CreateService().GetDetailAsync(customerId);

        var order = Assert.Single(result.Orders);
        Assert.Equal(100, order.OrderedQuantity);
        Assert.Equal(80, order.DeliveredQuantity);
        Assert.Equal(60, order.InvoicedQuantity);
        Assert.Equal(20, order.RemainingDeliveryQuantity);
        Assert.Equal(20, order.RemainingInvoiceQuantity);
        Assert.Equal(2, order.Documents.Count);
    }

    private static Invoice Invoice(
        Guid customerId,
        InvoiceType type,
        decimal total,
        decimal paid,
        DocumentKind kind = DocumentKind.Invoice) =>
        new()
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            InvoiceNumber = $"BLG-{Guid.NewGuid():N}",
            Type = type,
            DocumentKind = kind,
            Status = InvoiceStatus.Issued,
            IssueDate = new DateTime(2026, 6, 1),
            DueDate = new DateTime(2026, 6, 30),
            GrandTotal = total,
            PaidAmount = paid
        };

    private static Payment Payment(
        Guid customerId,
        PaymentDirection direction,
        decimal amount,
        decimal allocated,
        Invoice invoice) =>
        new()
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            PaymentNumber = $"ODM-{Guid.NewGuid():N}",
            Direction = direction,
            Amount = amount,
            Account = new TreasuryAccount { Name = "Banka" },
            Allocations = allocated == 0
                ? new List<PaymentAllocation>()
                : new List<PaymentAllocation>
                {
                    new() { InvoiceId = invoice.Id, Invoice = invoice, Amount = allocated }
                }
        };
}
