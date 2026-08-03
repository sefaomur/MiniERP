using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Customer;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

/// <summary>
/// Bir carinin ticari belge, sipariş ve para hareketlerini tek okumalık modelde toplar.
/// Hesaplamalar satış ve alış yönünü birbirine netleştirmeden ayrı tutar.
/// </summary>
public class CustomerAccountService : ICustomerAccountService
{
    private readonly ICustomerRepository _customers;
    private readonly IInvoiceRepository _invoices;
    private readonly IPaymentRepository _payments;
    private readonly ISalesOrderRepository _salesOrders;
    private readonly IPurchaseOrderRepository _purchaseOrders;

    public CustomerAccountService(
        ICustomerRepository customers,
        IInvoiceRepository invoices,
        IPaymentRepository payments,
        ISalesOrderRepository salesOrders,
        IPurchaseOrderRepository purchaseOrders)
    {
        _customers = customers;
        _invoices = invoices;
        _payments = payments;
        _salesOrders = salesOrders;
        _purchaseOrders = purchaseOrders;
    }

    public async Task<CustomerAccountDetailDto> GetDetailAsync(
        Guid customerId,
        DateTime? asOf = null)
    {
        var customer = await _customers.GetByIdAsync(customerId)
            ?? throw new NotFoundException("Cari bulunamadı.");
        var referenceDate = (asOf ?? DateTime.UtcNow).Date;

        var documents = (await _invoices.GetDocumentsByCustomerAsync(customerId)).ToList();
        var payments = (await _payments.GetByCustomerAsync(customerId)).ToList();
        var salesOrders = await _salesOrders.GetByCustomerAsync(customerId);
        var purchaseOrders = await _purchaseOrders.GetBySupplierAsync(customerId);

        var financialDocuments = documents.Where(IsFinanciallyEffective).ToList();
        var activePayments = payments.Where(p => !p.IsCancelled).ToList();

        var sales = BuildSide(
            financialDocuments,
            activePayments,
            InvoiceType.Sales,
            PaymentDirection.Incoming,
            referenceDate);
        var purchase = BuildSide(
            financialDocuments,
            activePayments,
            InvoiceType.Purchase,
            PaymentDirection.Outgoing,
            referenceDate);

        var mappedDocuments = documents
            .Select(i => MapDocument(i, referenceDate))
            .ToList();

        var orders = salesOrders
            .Select(o => MapSalesOrder(o, documents, referenceDate))
            .Concat(purchaseOrders.Select(o => MapPurchaseOrder(o, documents, referenceDate)))
            .OrderByDescending(o => o.OrderDate)
            .ToList();

        return new CustomerAccountDetailDto
        {
            CustomerId = customer.Id,
            CustomerName = customer.Name,
            CustomerType = customer.Type,
            TaxNumber = customer.TaxNumber,
            Phone = customer.Phone,
            Email = customer.Email,
            Address = customer.Address,
            City = customer.City,
            DefaultPaymentTermDays = customer.DefaultPaymentTermDays,
            CreditLimit = customer.CreditLimit,
            AsOf = referenceDate,
            Sales = sales,
            Purchase = purchase,
            NetPosition = sales.LedgerBalance - purchase.LedgerBalance,
            Documents = mappedDocuments,
            Payments = payments
                .OrderByDescending(p => p.PaymentDate)
                .Select(MapPayment)
                .ToList(),
            Entries = BuildEntries(financialDocuments, activePayments),
            Orders = orders
        };
    }

    private static CustomerAccountSideDto BuildSide(
        IReadOnlyCollection<Invoice> documents,
        IReadOnlyCollection<Payment> payments,
        InvoiceType invoiceType,
        PaymentDirection direction,
        DateTime asOf)
    {
        var sideDocuments = documents.Where(i => i.Type == invoiceType).ToList();
        var debitDocuments = sideDocuments
            .Where(i => i.DocumentKind is DocumentKind.Invoice or DocumentKind.DebitNote)
            .ToList();
        var creditNotes = sideDocuments
            .Where(i => i.DocumentKind == DocumentKind.CreditNote)
            .ToList();
        var sidePayments = payments.Where(p => p.Direction == direction).ToList();

        var paymentAmount = sidePayments.Sum(p => p.Amount);
        var allocated = sidePayments.Sum(p => p.Allocations.Sum(a => a.Amount));
        var gross = debitDocuments.Sum(i => i.GrandTotal);
        var credits = creditNotes.Sum(i => i.GrandTotal);

        var open = debitDocuments.Where(i => i.RemainingAmount > 0).ToList();
        var overdue = open
            .Where(i => (i.DueDate ?? i.IssueDate).Date < asOf)
            .Sum(i => i.RemainingAmount);

        return new CustomerAccountSideDto
        {
            GrossInvoiceAmount = gross,
            CreditNoteAmount = credits,
            PaymentAmount = paymentAmount,
            AllocatedPaymentAmount = allocated,
            AdvanceAmount = paymentAmount - allocated,
            LedgerBalance = gross - credits - paymentAmount,
            OpenInvoiceBalance = open.Sum(i => i.RemainingAmount),
            OverdueAmount = overdue,
            OpenInvoiceCount = open.Count
        };
    }

    private static CustomerOrderProgressDto MapSalesOrder(
        SalesOrder order,
        IReadOnlyCollection<Invoice> allDocuments,
        DateTime asOf)
    {
        var documents = allDocuments
            .Where(i => i.SourceSalesOrderId == order.Id)
            .ToList();
        var effectiveInvoices = documents
            .Where(i => i.DocumentKind == DocumentKind.Invoice && IsFinanciallyEffective(i))
            .ToList();

        var lines = order.Lines.GroupBy(line => line.ProductId).Select(group =>
        {
            var invoiceLines = effectiveInvoices
                .SelectMany(i => i.Lines)
                .Where(l => l.ProductId == group.Key)
                .ToList();
            var first = group.First();
            var ordered = group.Sum(line => line.Quantity);
            var orderedNet = group.Sum(line => line.Quantity * line.UnitPrice);
            var invoicedQuantity = invoiceLines.Sum(l => l.Quantity);
            var delivered = group.Sum(line => line.DeliveredQuantity);

            return new CustomerOrderLineProgressDto
            {
                ProductId = group.Key,
                ProductName = first.Product?.Name ?? string.Empty,
                Sku = first.Product?.Sku ?? string.Empty,
                OrderedQuantity = ordered,
                DeliveredQuantity = delivered,
                InvoicedQuantity = invoicedQuantity,
                RemainingDeliveryQuantity = Math.Max(0, ordered - delivered),
                RemainingInvoiceQuantity = Math.Max(0, delivered - invoicedQuantity),
                DeliveryVarianceQuantity = Math.Max(0, delivered - ordered),
                InvoiceVarianceQuantity = Math.Max(0, invoicedQuantity - delivered),
                UnitPrice = ordered == 0 ? 0 : orderedNet / ordered,
                OrderedNetAmount = orderedNet,
                InvoicedAmount = invoiceLines.Sum(l => l.Quantity * l.UnitPrice)
            };
        }).ToList();

        return BuildOrder(
            order.Id,
            order.OrderNumber,
            InvoiceType.Sales,
            order.OrderDate,
            (int)order.Status,
            lines,
            documents,
            asOf);
    }

    private static CustomerOrderProgressDto MapPurchaseOrder(
        PurchaseOrder order,
        IReadOnlyCollection<Invoice> allDocuments,
        DateTime asOf)
    {
        var documents = allDocuments
            .Where(i => i.SourcePurchaseOrderId == order.Id)
            .ToList();
        var effectiveInvoices = documents
            .Where(i => i.DocumentKind == DocumentKind.Invoice && IsFinanciallyEffective(i))
            .ToList();

        var lines = order.Lines.GroupBy(line => line.ProductId).Select(group =>
        {
            var invoiceLines = effectiveInvoices
                .SelectMany(i => i.Lines)
                .Where(l => l.ProductId == group.Key)
                .ToList();
            var first = group.First();
            var ordered = group.Sum(line => line.Quantity);
            var orderedNet = group.Sum(line => line.Quantity * line.UnitPrice);
            var invoicedQuantity = invoiceLines.Sum(l => l.Quantity);
            var delivered = group.Sum(line => line.ReceivedQuantity);

            return new CustomerOrderLineProgressDto
            {
                ProductId = group.Key,
                ProductName = first.Product?.Name ?? string.Empty,
                Sku = first.Product?.Sku ?? string.Empty,
                OrderedQuantity = ordered,
                DeliveredQuantity = delivered,
                InvoicedQuantity = invoicedQuantity,
                RemainingDeliveryQuantity = Math.Max(0, ordered - delivered),
                RemainingInvoiceQuantity = Math.Max(0, delivered - invoicedQuantity),
                DeliveryVarianceQuantity = Math.Max(0, delivered - ordered),
                InvoiceVarianceQuantity = Math.Max(0, invoicedQuantity - delivered),
                UnitPrice = ordered == 0 ? 0 : orderedNet / ordered,
                OrderedNetAmount = orderedNet,
                InvoicedAmount = invoiceLines.Sum(l => l.Quantity * l.UnitPrice)
            };
        }).ToList();

        return BuildOrder(
            order.Id,
            order.OrderNumber,
            InvoiceType.Purchase,
            order.OrderDate,
            (int)order.Status,
            lines,
            documents,
            asOf);
    }

    private static CustomerOrderProgressDto BuildOrder(
        Guid id,
        string number,
        InvoiceType type,
        DateTime date,
        int status,
        List<CustomerOrderLineProgressDto> lines,
        IReadOnlyCollection<Invoice> documents,
        DateTime asOf) =>
        new()
        {
            Id = id,
            OrderNumber = number,
            Type = type,
            OrderDate = date,
            Status = status,
            OrderedNetAmount = lines.Sum(l => l.OrderedNetAmount),
            InvoicedAmount = lines.Sum(l => l.InvoicedAmount),
            OrderedQuantity = lines.Sum(l => l.OrderedQuantity),
            DeliveredQuantity = lines.Sum(l => l.DeliveredQuantity),
            InvoicedQuantity = lines.Sum(l => l.InvoicedQuantity),
            RemainingDeliveryQuantity = lines.Sum(l => l.RemainingDeliveryQuantity),
            RemainingInvoiceQuantity = lines.Sum(l => l.RemainingInvoiceQuantity),
            Lines = lines,
            Documents = documents
                .OrderBy(i => i.IssueDate)
                .Select(i => MapDocument(i, asOf))
                .ToList()
        };

    private static CustomerAccountDocumentDto MapDocument(Invoice invoice, DateTime asOf)
    {
        var dueDate = (invoice.DueDate ?? invoice.IssueDate).Date;
        var canBeOverdue =
            invoice.DocumentKind is DocumentKind.Invoice or DocumentKind.DebitNote &&
            IsFinanciallyEffective(invoice) &&
            invoice.RemainingAmount > 0;

        return new CustomerAccountDocumentDto
        {
            Id = invoice.Id,
            DocumentNumber = invoice.InvoiceNumber,
            ExternalDocumentNumber = invoice.ExternalInvoiceNumber,
            Type = invoice.Type,
            DocumentKind = invoice.DocumentKind,
            Status = invoice.Status,
            IssueDate = invoice.IssueDate,
            DueDate = invoice.DueDate,
            DaysOverdue = canBeOverdue ? Math.Max(0, (asOf - dueDate).Days) : 0,
            GrandTotal = invoice.GrandTotal,
            PaidAmount = invoice.PaidAmount,
            RemainingAmount = invoice.DocumentKind == DocumentKind.Waybill
                ? 0
                : invoice.RemainingAmount,
            SourceWaybillId = invoice.SourceWaybillId,
            SourceWaybillNumber = invoice.SourceWaybill?.InvoiceNumber,
            SourceSalesOrderId = invoice.SourceSalesOrderId,
            SourceSalesOrderNumber = invoice.SourceSalesOrder?.OrderNumber,
            SourcePurchaseOrderId = invoice.SourcePurchaseOrderId,
            SourcePurchaseOrderNumber = invoice.SourcePurchaseOrder?.OrderNumber,
            SourceInvoiceId = invoice.SourceInvoiceId,
            SourceInvoiceNumber = invoice.SourceInvoice?.InvoiceNumber
        };
    }

    private static CustomerAccountPaymentDto MapPayment(Payment payment)
    {
        var allocated = payment.Allocations.Sum(a => a.Amount);
        return new CustomerAccountPaymentDto
        {
            Id = payment.Id,
            PaymentNumber = payment.PaymentNumber,
            Direction = payment.Direction,
            Method = payment.Method,
            AccountName = payment.Account?.Name ?? string.Empty,
            PaymentDate = payment.PaymentDate,
            Amount = payment.Amount,
            AllocatedAmount = allocated,
            AdvanceAmount = payment.Amount - allocated,
            ReferenceNumber = payment.ReferenceNumber,
            Description = payment.Description,
            IsCancelled = payment.IsCancelled
        };
    }

    private static List<CustomerAccountEntryDto> BuildEntries(
        IEnumerable<Invoice> documents,
        IEnumerable<Payment> payments)
    {
        var entries = documents.Select(invoice =>
        {
            var isCreditNote = invoice.DocumentKind == DocumentKind.CreditNote;
            var amount = isCreditNote ? -invoice.GrandTotal : invoice.GrandTotal;
            var isSales = invoice.Type == InvoiceType.Sales;

            return new CustomerAccountEntryDto
            {
                Date = invoice.IssueDate,
                EntryType = invoice.DocumentKind switch
                {
                    DocumentKind.CreditNote => "Alacak dekontu",
                    DocumentKind.DebitNote => "Borç dekontu",
                    _ => isSales ? "Satış faturası" : "Alış faturası"
                },
                DocumentNumber = invoice.InvoiceNumber,
                Description = invoice.Description,
                ReceivableChange = isSales ? amount : 0,
                PayableChange = isSales ? 0 : amount,
                NetChange = isSales ? amount : -amount,
                InvoiceId = invoice.Id
            };
        }).Concat(payments.Select(payment =>
        {
            var isIncoming = payment.Direction == PaymentDirection.Incoming;
            return new CustomerAccountEntryDto
            {
                Date = payment.PaymentDate,
                EntryType = isIncoming ? "Tahsilat" : "Ödeme",
                DocumentNumber = payment.PaymentNumber,
                Description = payment.Description,
                ReceivableChange = isIncoming ? -payment.Amount : 0,
                PayableChange = isIncoming ? 0 : -payment.Amount,
                NetChange = isIncoming ? -payment.Amount : payment.Amount,
                PaymentId = payment.Id
            };
        }))
        .OrderBy(e => e.Date)
        .ThenBy(e => e.InvoiceId.HasValue ? 0 : 1)
        .ThenBy(e => e.DocumentNumber)
        .ToList();

        decimal running = 0;
        foreach (var entry in entries)
        {
            running += entry.NetChange;
            entry.RunningNetPosition = running;
        }

        return entries;
    }

    private static bool IsFinanciallyEffective(Invoice invoice) =>
        invoice.DocumentKind != DocumentKind.Waybill &&
        invoice.Status is not (
            InvoiceStatus.Draft or
            InvoiceStatus.PendingWarehouse or
            InvoiceStatus.Cancelled or
            InvoiceStatus.Rejected);
}
