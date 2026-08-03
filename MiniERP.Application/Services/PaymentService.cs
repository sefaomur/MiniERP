using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Payment;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class PaymentService : IPaymentService
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly ITreasuryAccountRepository _treasuryAccounts;
    private readonly IDocumentNumberService _documentNumbers;
    private readonly IAuditService _auditService;
    private readonly IUnitOfWork _unitOfWork;

    public PaymentService(
        IPaymentRepository paymentRepository,
        IInvoiceRepository invoiceRepository,
        ICustomerRepository customerRepository,
        ITreasuryAccountRepository treasuryAccounts,
        IDocumentNumberService documentNumbers,
        IAuditService auditService,
        IUnitOfWork unitOfWork)
    {
        _paymentRepository = paymentRepository;
        _invoiceRepository = invoiceRepository;
        _customerRepository = customerRepository;
        _treasuryAccounts = treasuryAccounts;
        _documentNumbers = documentNumbers;
        _auditService = auditService;
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyList<PaymentDto>> GetAllAsync()
    {
        var payments = await _paymentRepository.GetAllAsync();
        return payments.Select(Map).ToList();
    }

    public async Task<PaymentDto?> GetByIdAsync(Guid id)
    {
        var payment = await _paymentRepository.GetByIdAsync(id);
        return payment == null ? null : Map(payment);
    }

    public async Task<PaymentDto> CreateAsync(CreatePaymentDto dto)
    {
        if (dto.Amount <= 0)
            throw new BusinessRuleException("Tutar 0'dan büyük olmalıdır.");

        var customer = await _customerRepository.GetByIdAsync(dto.CustomerId)
            ?? throw new NotFoundException("Cari bulunamadı.");

        var invoiceType = ResolveInvoiceType(dto.Direction);
        if (dto.Direction == PaymentDirection.Incoming && !CustomerRolePolicy.CanBuy(customer.Type))
            throw new BusinessRuleException("Tahsilat yalnızca müşteri carisinden yapılabilir.");
        if (dto.Direction == PaymentDirection.Outgoing && !CustomerRolePolicy.CanSupply(customer.Type))
            throw new BusinessRuleException("Ödeme yalnızca tedarikçi carisine yapılabilir.");

        var account = await ResolveAccountAsync(dto.AccountId, dto.Method);

        var payment = new Payment
        {
            PaymentNumber = string.Empty,
            CustomerId = customer.Id,
            Direction = dto.Direction,
            Method = dto.Method,
            AccountId = account.Id,
            Amount = dto.Amount,
            PaymentDate = dto.PaymentDate ?? DateTime.UtcNow,
            ReferenceNumber = string.IsNullOrWhiteSpace(dto.ReferenceNumber) ? null : dto.ReferenceNumber.Trim(),
            Description = string.IsNullOrWhiteSpace(dto.Description) ? null : dto.Description.Trim(),
            Allocations = new List<PaymentAllocation>()
        };

        var touchedInvoices = new List<Invoice>();

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            payment.PaymentNumber = await _documentNumbers.NextAsync(
                dto.Direction == PaymentDirection.Incoming ? DocumentTypes.Collection : DocumentTypes.Payment);

            if (dto.Allocations is { Count: > 0 })
                await ApplyExplicitAllocationsAsync(dto, payment, invoiceType, touchedInvoices);
            else
                await ApplyAutoAllocationsAsync(dto, payment, invoiceType, touchedInvoices);

            foreach (var invoice in touchedInvoices)
            {
                if (invoice.PaidAmount >= invoice.GrandTotal)
                    invoice.Status = InvoiceStatus.Paid;
            }

            await _paymentRepository.AddAsync(payment);

            var label = dto.Direction == PaymentDirection.Incoming ? "Tahsilat" : "Ödeme";
            var allocated = payment.Allocations.Sum(a => a.Amount);
            await _auditService.LogAsync(
                AuditActions.Created,
                AuditEntityTypes.Payment,
                payment.Id,
                payment.PaymentNumber,
                $"{label} kaydedildi: {customer.Name} / {payment.Amount:N2} " +
                $"(mahsup {allocated:N2}, avans {payment.Amount - allocated:N2})");

            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        var refreshed = await _paymentRepository.GetByIdAsync(payment.Id);
        return Map(refreshed ?? payment);
    }

    public async Task<PaymentDto> CancelAsync(Guid id, CancelPaymentDto dto)
    {
        var reason = dto?.Reason?.Trim();
        if (string.IsNullOrWhiteSpace(reason))
            throw new BusinessRuleException("İptal gerekçesi zorunludur.");

        var payment = await _paymentRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Kayıt bulunamadı.");

        if (payment.IsCancelled)
            throw new BusinessRuleException("Kayıt zaten iptal edilmiş.");

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            foreach (var allocation in payment.Allocations)
            {
                var invoice = await _invoiceRepository.GetByIdAsync(allocation.InvoiceId);
                if (invoice == null)
                    continue;

                invoice.PaidAmount = Math.Max(0, invoice.PaidAmount - allocation.Amount);
                if (invoice.Status == InvoiceStatus.Paid && invoice.PaidAmount < invoice.GrandTotal)
                    invoice.Status = InvoiceStatus.Issued;
            }

            // Mali kayıt silinmez; iptal edilir ve cari ekstrede iz bırakır.
            payment.IsCancelled = true;
            payment.CancelledAt = DateTime.UtcNow;
            payment.CancellationReason = reason;

            await _auditService.LogAsync(
                AuditActions.Cancelled,
                AuditEntityTypes.Payment,
                payment.Id,
                payment.PaymentNumber,
                $"Kayıt iptal edildi ({reason}); mahsuplar geri alındı ({payment.Amount:N2}).");

            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        var refreshed = await _paymentRepository.GetByIdAsync(payment.Id);
        return Map(refreshed ?? payment);
    }

    public async Task<IReadOnlyList<OpenInvoiceDto>> GetOpenInvoicesAsync(Guid customerId, PaymentDirection direction)
    {
        var invoices = await _invoiceRepository.GetOpenByCustomerAsync(customerId, ResolveInvoiceType(direction));
        return invoices.Select(i => new OpenInvoiceDto
        {
            Id = i.Id,
            InvoiceNumber = i.InvoiceNumber,
            ExternalInvoiceNumber = i.ExternalInvoiceNumber,
            Type = i.Type,
            IssueDate = i.IssueDate,
            GrandTotal = i.GrandTotal,
            PaidAmount = i.PaidAmount,
            RemainingAmount = i.RemainingAmount
        }).ToList();
    }

    public async Task<AgingReportDto> GetAgingAsync(PaymentDirection direction, DateTime? asOf = null)
    {
        var invoices = await _invoiceRepository.GetOpenAsync(ResolveInvoiceType(direction));
        return AgingCalculator.Build(invoices, direction, asOf?.Date ?? DateTime.UtcNow.Date);
    }

    public async Task<IReadOnlyList<CustomerBalanceDto>> GetBalancesAsync()
    {
        var customers = (await _customerRepository.GetAllAsync()).ToList();
        var invoices = (await _invoiceRepository.GetAllAsync())
            .Where(i =>
                (i.DocumentKind == DocumentKind.Invoice ||
                 i.DocumentKind == DocumentKind.CreditNote ||
                 i.DocumentKind == DocumentKind.DebitNote) &&
                i.Status != InvoiceStatus.Draft &&
                i.Status != InvoiceStatus.Cancelled &&
                i.Status != InvoiceStatus.Rejected &&
                i.Status != InvoiceStatus.PendingWarehouse)
            .ToList();
        var payments = (await _paymentRepository.GetAllAsync())
            .Where(p => !p.IsCancelled)
            .ToList();

        var invoicesByCustomer = invoices.GroupBy(i => i.CustomerId)
            .ToDictionary(g => g.Key, g => g.ToList());
        var paymentsByCustomer = payments.GroupBy(p => p.CustomerId)
            .ToDictionary(g => g.Key, g => g.ToList());

        return customers.Select(c =>
        {
            var customerDocs = invoicesByCustomer.TryGetValue(c.Id, out var list)
                ? list
                : new List<Invoice>();
            var salesDocs = customerDocs.Where(i => i.Type == InvoiceType.Sales).ToList();
            var purchaseDocs = customerDocs.Where(i => i.Type == InvoiceType.Purchase).ToList();
            var customerPayments = paymentsByCustomer.TryGetValue(c.Id, out var paymentList)
                ? paymentList
                : new List<Payment>();

            static decimal Gross(IEnumerable<Invoice> docs) => docs
                .Where(i => i.DocumentKind is DocumentKind.Invoice or DocumentKind.DebitNote)
                .Sum(i => i.GrandTotal);
            static decimal Credits(IEnumerable<Invoice> docs) => docs
                .Where(i => i.DocumentKind == DocumentKind.CreditNote)
                .Sum(i => i.GrandTotal);

            var salesGross = Gross(salesDocs);
            var purchaseGross = Gross(purchaseDocs);
            var salesCredits = Credits(salesDocs);
            var purchaseCredits = Credits(purchaseDocs);
            var collections = customerPayments
                .Where(p => p.Direction == PaymentDirection.Incoming)
                .Sum(p => p.Amount);
            var outgoingPayments = customerPayments
                .Where(p => p.Direction == PaymentDirection.Outgoing)
                .Sum(p => p.Amount);
            var receivable = salesGross - salesCredits - collections;
            var payable = purchaseGross - purchaseCredits - outgoingPayments;

            return new CustomerBalanceDto
            {
                CustomerId = c.Id,
                CustomerName = c.Name,
                CustomerType = c.Type,
                TotalInvoiced = salesGross + purchaseGross,
                TotalPaid = collections + outgoingPayments + salesCredits + purchaseCredits,
                ReceivableBalance = receivable,
                PayableBalance = payable,
                Balance = receivable - payable,
                OpenInvoiceCount = customerDocs.Count(i =>
                    (i.DocumentKind == DocumentKind.Invoice || i.DocumentKind == DocumentKind.DebitNote) &&
                    i.RemainingAmount > 0)
            };
        })
        .OrderByDescending(b => Math.Abs(b.Balance))
        .ToList();
    }

    public async Task<CustomerStatementDto> GetStatementAsync(Guid customerId)
    {
        var customer = await _customerRepository.GetByIdAsync(customerId)
            ?? throw new NotFoundException("Cari bulunamadı.");

        var invoices = (await _invoiceRepository.GetByCustomerAsync(customerId))
            .Where(i => i.Status != InvoiceStatus.Draft
                && i.Status != InvoiceStatus.Cancelled
                && i.Status != InvoiceStatus.Rejected)
            .ToList();
        var payments = (await _paymentRepository.GetByCustomerAsync(customerId))
            .Where(p => !p.IsCancelled)
            .ToList();

        var lines = new List<CustomerStatementLineDto>();
        lines.AddRange(invoices.Select(i =>
        {
            var isCredit = i.DocumentKind == DocumentKind.CreditNote;
            return new CustomerStatementLineDto
            {
                Date = i.IssueDate,
                DocumentType = i.DocumentKind switch
                {
                    DocumentKind.CreditNote => "Alacak dekontu",
                    DocumentKind.DebitNote => "Borç dekontu",
                    _ => "Fatura"
                },
                DocumentNumber = i.InvoiceNumber,
                Description = i.Description,
                Debit = isCredit ? 0 : i.GrandTotal,
                Credit = isCredit ? i.GrandTotal : 0,
                InvoiceId = i.Id
            };
        }));
        lines.AddRange(payments.Select(p => new CustomerStatementLineDto
        {
            Date = p.PaymentDate,
            DocumentType = p.Direction == PaymentDirection.Incoming ? "Tahsilat" : "Ödeme",
            DocumentNumber = p.PaymentNumber,
            Description = p.Description,
            Debit = 0,
            Credit = p.Amount,
            PaymentId = p.Id
        }));

        var ordered = lines
            .OrderBy(l => l.Date)
            .ThenByDescending(l => l.Debit)
            .ToList();

        var running = 0m;
        foreach (var line in ordered)
        {
            running += line.Debit - line.Credit;
            line.RunningBalance = running;
        }

        return new CustomerStatementDto
        {
            CustomerId = customer.Id,
            CustomerName = customer.Name,
            CustomerType = customer.Type,
            TotalDebit = ordered.Sum(l => l.Debit),
            TotalCredit = ordered.Sum(l => l.Credit),
            Balance = running,
            Lines = ordered
        };
    }

    private async Task ApplyExplicitAllocationsAsync(
        CreatePaymentDto dto,
        Payment payment,
        InvoiceType invoiceType,
        List<Invoice> touchedInvoices)
    {
        var total = 0m;
        foreach (var request in dto.Allocations!)
        {
            if (request.Amount <= 0)
                throw new BusinessRuleException("Mahsup tutarı 0'dan büyük olmalıdır.");

            var invoice = await _invoiceRepository.GetByIdAsync(request.InvoiceId)
                ?? throw new NotFoundException($"Fatura bulunamadı: {request.InvoiceId}");

            if (invoice.DocumentKind != DocumentKind.Invoice)
                throw new BusinessRuleException("İrsaliyeye mahsup yapılamaz.");
            if (invoice.CustomerId != dto.CustomerId)
                throw new BusinessRuleException($"Fatura başka bir cariye ait: {invoice.InvoiceNumber}");
            if (invoice.Type != invoiceType)
                throw new BusinessRuleException($"Fatura türü işlemle uyumsuz: {invoice.InvoiceNumber}");
            if (invoice.Status is InvoiceStatus.Draft or InvoiceStatus.PendingWarehouse)
                throw new BusinessRuleException($"Kesinleşmemiş faturaya mahsup yapılamaz: {invoice.InvoiceNumber}");
            if (invoice.Status == InvoiceStatus.Cancelled)
                throw new BusinessRuleException($"İptal edilmiş faturaya mahsup yapılamaz: {invoice.InvoiceNumber}");
            if (touchedInvoices.Any(i => i.Id == invoice.Id))
                throw new BusinessRuleException($"Aynı fatura birden fazla satırda: {invoice.InvoiceNumber}");
            if (request.Amount > invoice.RemainingAmount)
                throw new BusinessRuleException(
                    $"Mahsup tutarı fatura kalanını aşıyor: {invoice.InvoiceNumber} " +
                    $"(kalan {invoice.RemainingAmount:N2})");

            total += request.Amount;
            if (total > dto.Amount)
                throw new BusinessRuleException("Mahsup toplamı belge tutarını aşamaz.");

            invoice.PaidAmount += request.Amount;
            touchedInvoices.Add(invoice);
            payment.Allocations.Add(new PaymentAllocation
            {
                InvoiceId = invoice.Id,
                Amount = request.Amount
            });
        }
    }

    private async Task ApplyAutoAllocationsAsync(
        CreatePaymentDto dto,
        Payment payment,
        InvoiceType invoiceType,
        List<Invoice> touchedInvoices)
    {
        var openInvoices = await _invoiceRepository.GetOpenByCustomerAsync(dto.CustomerId, invoiceType);
        var remaining = dto.Amount;

        foreach (var invoice in openInvoices)
        {
            if (remaining <= 0)
                break;

            var portion = Math.Min(remaining, invoice.RemainingAmount);
            if (portion <= 0)
                continue;

            invoice.PaidAmount += portion;
            remaining -= portion;
            touchedInvoices.Add(invoice);
            payment.Allocations.Add(new PaymentAllocation
            {
                InvoiceId = invoice.Id,
                Amount = portion
            });
        }
    }

    private async Task<TreasuryAccount> ResolveAccountAsync(Guid? accountId, PaymentMethod method)
    {
        if (accountId is Guid id && id != Guid.Empty)
        {
            var account = await _treasuryAccounts.GetByIdAsync(id)
                ?? throw new NotFoundException("Kasa/banka hesabı bulunamadı.");
            if (!account.IsActive)
                throw new BusinessRuleException("Seçilen hesap pasif.");
            return account;
        }

        var preferredType = method == PaymentMethod.Cash
            ? TreasuryAccountType.Cash
            : TreasuryAccountType.Bank;

        var fallback = await _treasuryAccounts.GetDefaultAsync(preferredType)
            ?? await _treasuryAccounts.GetDefaultAsync(
                preferredType == TreasuryAccountType.Cash
                    ? TreasuryAccountType.Bank
                    : TreasuryAccountType.Cash);

        if (fallback == null)
            throw new BusinessRuleException(
                "Aktif kasa/banka hesabı yok. Önce Hazine hesaplarını oluşturun.");

        return fallback;
    }

    private static InvoiceType ResolveInvoiceType(PaymentDirection direction) =>
        direction == PaymentDirection.Incoming ? InvoiceType.Sales : InvoiceType.Purchase;

    private static PaymentDto Map(Payment p)
    {
        var allocated = p.Allocations.Sum(a => a.Amount);
        return new PaymentDto
        {
            Id = p.Id,
            PaymentNumber = p.PaymentNumber,
            CustomerId = p.CustomerId,
            CustomerName = p.Customer?.Name ?? "",
            Direction = p.Direction,
            Method = p.Method,
            AccountId = p.AccountId,
            AccountName = p.Account?.Name ?? "",
            Amount = p.Amount,
            AllocatedAmount = allocated,
            UnallocatedAmount = p.Amount - allocated,
            PaymentDate = p.PaymentDate,
            ReferenceNumber = p.ReferenceNumber,
            Description = p.Description,
            CreatedAt = p.CreatedAt,
            IsCancelled = p.IsCancelled,
            CancelledAt = p.CancelledAt,
            CancellationReason = p.CancellationReason,
            Allocations = p.Allocations.Select(a => new PaymentAllocationDto
            {
                Id = a.Id,
                InvoiceId = a.InvoiceId,
                InvoiceNumber = a.Invoice?.InvoiceNumber ?? "",
                InvoiceGrandTotal = a.Invoice?.GrandTotal ?? 0,
                Amount = a.Amount
            }).ToList()
        };
    }
}
