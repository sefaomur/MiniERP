using MiniERP.Application.Common;
using MiniERP.Application.DTOs.Invoice;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Tests.Common;

public class ThreeWayMatchPolicyTests
{
    [Fact]
    public void Evaluate_MatchingQtyAndPrice_IsMatched()
    {
        var productId = Guid.NewGuid();
        var lineId = Guid.NewGuid();
        var (order, waybill) = Build(productId, lineId, orderedQty: 10, orderedPrice: 100m, receivedQty: 10, waybillPrice: 100m);

        var result = ThreeWayMatchPolicy.Evaluate(order, waybill, new[]
        {
            new SupplierInvoiceLineDto { InvoiceLineId = lineId, Quantity = 10, UnitPrice = 100m }
        });

        Assert.True(result.IsMatched);
        Assert.False(result.HasBlockingVariance);
        Assert.False(result.RequiresOverrideReason);
        Assert.Equal(ThreeWayMatchStatus.Matched, result.SuggestedStatus);
    }

    [Fact]
    public void Evaluate_PriceVarianceWithinTolerance_IsMatched()
    {
        var productId = Guid.NewGuid();
        var lineId = Guid.NewGuid();
        var (order, waybill) = Build(productId, lineId, orderedQty: 10, orderedPrice: 100m, receivedQty: 10, waybillPrice: 100m);

        // %0.5 sapma — tolerans %1
        var result = ThreeWayMatchPolicy.Evaluate(order, waybill, new[]
        {
            new SupplierInvoiceLineDto { InvoiceLineId = lineId, Quantity = 10, UnitPrice = 100.50m }
        });

        Assert.True(result.IsMatched);
        Assert.False(result.RequiresOverrideReason);
    }

    [Fact]
    public void Evaluate_PriceVarianceAboveTolerance_RequiresOverride()
    {
        var productId = Guid.NewGuid();
        var lineId = Guid.NewGuid();
        var (order, waybill) = Build(productId, lineId, orderedQty: 10, orderedPrice: 100m, receivedQty: 10, waybillPrice: 100m);

        var result = ThreeWayMatchPolicy.Evaluate(order, waybill, new[]
        {
            new SupplierInvoiceLineDto { InvoiceLineId = lineId, Quantity = 10, UnitPrice = 105m }
        });

        Assert.False(result.IsMatched);
        Assert.False(result.HasBlockingVariance);
        Assert.True(result.RequiresOverrideReason);
        Assert.Equal(ThreeWayMatchStatus.PriceVarianceAccepted, result.SuggestedStatus);
    }

    [Fact]
    public void Evaluate_QuantityMismatch_IsBlocking()
    {
        var productId = Guid.NewGuid();
        var lineId = Guid.NewGuid();
        var (order, waybill) = Build(productId, lineId, orderedQty: 10, orderedPrice: 100m, receivedQty: 10, waybillPrice: 100m);

        var result = ThreeWayMatchPolicy.Evaluate(order, waybill, new[]
        {
            new SupplierInvoiceLineDto { InvoiceLineId = lineId, Quantity = 9, UnitPrice = 100m }
        });

        Assert.True(result.HasBlockingVariance);
        Assert.False(result.RequiresOverrideReason);
        Assert.False(result.IsMatched);
    }

    private static (PurchaseOrder Order, Invoice Waybill) Build(
        Guid productId,
        Guid lineId,
        int orderedQty,
        decimal orderedPrice,
        int receivedQty,
        decimal waybillPrice)
    {
        var order = new PurchaseOrder
        {
            Id = Guid.NewGuid(),
            OrderNumber = "SAS-1",
            Lines =
            {
                new PurchaseOrderLine
                {
                    ProductId = productId,
                    Quantity = orderedQty,
                    UnitPrice = orderedPrice
                }
            }
        };

        var waybill = new Invoice
        {
            Id = Guid.NewGuid(),
            Type = InvoiceType.Purchase,
            DocumentKind = DocumentKind.Waybill,
            Status = InvoiceStatus.Issued,
            SourcePurchaseOrderId = order.Id,
            Lines =
            {
                new InvoiceLine
                {
                    Id = lineId,
                    ProductId = productId,
                    ProductName = "Hammadde",
                    Quantity = receivedQty,
                    UnitPrice = waybillPrice
                }
            }
        };

        return (order, waybill);
    }
}
