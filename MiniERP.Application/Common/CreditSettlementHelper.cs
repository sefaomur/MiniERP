using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Common;

/// <summary>Alacak dekontunu kaynak faturaya mahsup eder (PaidAmount artırır).</summary>
public static class CreditSettlementHelper
{
    public static decimal Apply(Invoice creditNote, Invoice source)
    {
        if (creditNote.DocumentKind != DocumentKind.CreditNote)
            throw new InvalidOperationException("Yalnızca alacak dekontu mahsup edilebilir.");

        var remainingCredit = creditNote.GrandTotal - creditNote.AppliedToSourceAmount;
        var amount = Math.Min(remainingCredit, source.RemainingAmount);
        if (amount <= 0)
            return 0;

        source.PaidAmount += amount;
        creditNote.AppliedToSourceAmount += amount;
        creditNote.PaidAmount = creditNote.AppliedToSourceAmount;

        if (source.PaidAmount >= source.GrandTotal &&
            source.Status is InvoiceStatus.Issued or InvoiceStatus.Paid)
            source.Status = InvoiceStatus.Paid;

        return amount;
    }

    public static void Reverse(Invoice creditNote, Invoice? source)
    {
        var amount = creditNote.AppliedToSourceAmount;
        if (amount <= 0)
            return;

        if (source != null)
        {
            source.PaidAmount = Math.Max(0, source.PaidAmount - amount);
            if (source.Status == InvoiceStatus.Paid && source.PaidAmount < source.GrandTotal)
                source.Status = InvoiceStatus.Issued;
        }

        creditNote.AppliedToSourceAmount = 0;
        creditNote.PaidAmount = 0;
    }
}
