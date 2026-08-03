using MiniERP.Application.DTOs.Invoice;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Common;

/// <summary>
/// PO (sipariş) × mal kabul (irsaliye) × tedarikçi faturası üçlü eşleşmesi.
/// Miktar: mal kabul (irsaliye) otoriterdir. Fiyat: PO otoriterdir.
/// </summary>
public static class ThreeWayMatchPolicy
{
    /// <summary>Satır bazlı birim fiyat sapma toleransı (%).</summary>
    public const decimal PriceTolerancePercent = 1.0m;

    public static ThreeWayMatchResultDto Evaluate(
        PurchaseOrder? order,
        Invoice waybill,
        IReadOnlyList<SupplierInvoiceLineDto> billed)
    {
        var billedByLine = billed
            .GroupBy(l => l.InvoiceLineId)
            .ToDictionary(g => g.Key, g => g.First());

        var lines = new List<ThreeWayMatchLineDto>();
        var notes = new List<string>();
        var hasQtyBlock = false;
        var hasPriceVariance = false;

        foreach (var waybillLine in waybill.Lines.OrderBy(l => l.ProductName))
        {
            var billedLine = billedByLine.TryGetValue(waybillLine.Id, out var b) ? b : null;
            var invoicedQty = billedLine?.Quantity ?? waybillLine.Quantity;
            var invoicedPrice = billedLine?.UnitPrice ?? waybillLine.UnitPrice;

            var poLine = order?.Lines.FirstOrDefault(l => l.ProductId == waybillLine.ProductId);
            var orderedQty = poLine?.Quantity ?? 0;
            var orderedPrice = poLine?.UnitPrice ?? waybillLine.UnitPrice;
            var receivedQty = waybillLine.Quantity;

            var qtyVar = invoicedQty - receivedQty;
            var priceVar = invoicedPrice - orderedPrice;
            var pricePct = orderedPrice == 0
                ? (invoicedPrice == 0 ? 0 : 100m)
                : Math.Abs(priceVar) / orderedPrice * 100m;

            var isBlocking = false;
            string? note = null;

            if (poLine == null)
            {
                isBlocking = true;
                hasQtyBlock = true;
                note = "Ürün satın alma siparişinde yok.";
            }
            else if (qtyVar != 0)
            {
                isBlocking = true;
                hasQtyBlock = true;
                note = $"Miktar uyuşmuyor (mal kabul {receivedQty}, fatura {invoicedQty}).";
            }
            else if (pricePct > PriceTolerancePercent)
            {
                hasPriceVariance = true;
                note = $"Fiyat sapması %{pricePct:0.##} (PO {orderedPrice:N2}, fatura {invoicedPrice:N2}).";
            }

            if (note != null)
                notes.Add($"{waybillLine.ProductName}: {note}");

            lines.Add(new ThreeWayMatchLineDto
            {
                InvoiceLineId = waybillLine.Id,
                ProductId = waybillLine.ProductId,
                ProductName = waybillLine.ProductName,
                OrderedQuantity = orderedQty,
                ReceivedQuantity = receivedQty,
                InvoicedQuantity = invoicedQty,
                OrderedUnitPrice = orderedPrice,
                InvoicedUnitPrice = invoicedPrice,
                QuantityVariance = qtyVar,
                PriceVariance = priceVar,
                PriceVariancePercent = decimal.Round(pricePct, 2, MidpointRounding.AwayFromZero),
                IsBlocking = isBlocking,
                Note = note
            });
        }

        // Faturada irsaliyede olmayan ekstra kalem girilmişse engelle.
        foreach (var extra in billed.Where(b => waybill.Lines.All(l => l.Id != b.InvoiceLineId)))
        {
            hasQtyBlock = true;
            notes.Add($"Bilinmeyen kalem (InvoiceLineId={extra.InvoiceLineId}).");
            lines.Add(new ThreeWayMatchLineDto
            {
                InvoiceLineId = extra.InvoiceLineId,
                ProductName = "(irsaliyede yok)",
                InvoicedQuantity = extra.Quantity,
                InvoicedUnitPrice = extra.UnitPrice,
                IsBlocking = true,
                Note = "İrsaliyede karşılığı yok."
            });
        }

        // Miktar sapması engellenir (mal kabul otoriter). Fiyat sapması gerekçeyle kabul edilebilir.
        ThreeWayMatchStatus status;
        if (hasQtyBlock)
            status = ThreeWayMatchStatus.QuantityVarianceAccepted;
        else if (hasPriceVariance)
            status = ThreeWayMatchStatus.PriceVarianceAccepted;
        else
            status = ThreeWayMatchStatus.Matched;

        var summary = notes.Count == 0
            ? "PO, mal kabul ve fatura uyumlu."
            : string.Join(" ", notes);

        return new ThreeWayMatchResultDto
        {
            WaybillId = waybill.Id,
            PurchaseOrderId = order?.Id ?? waybill.SourcePurchaseOrderId,
            PurchaseOrderNumber = order?.OrderNumber,
            IsMatched = status == ThreeWayMatchStatus.Matched,
            HasBlockingVariance = hasQtyBlock,
            RequiresOverrideReason = !hasQtyBlock && hasPriceVariance,
            SuggestedStatus = status,
            Summary = summary,
            Lines = lines
        };
    }
}
