using MiniERP.Application.DTOs.Payment;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services.Interfaces;

public interface IPaymentService
{
    Task<IReadOnlyList<PaymentDto>> GetAllAsync();
    Task<PaymentDto?> GetByIdAsync(Guid id);
    Task<PaymentDto> CreateAsync(CreatePaymentDto dto);
    Task<PaymentDto> CancelAsync(Guid id, CancelPaymentDto dto);

    Task<IReadOnlyList<OpenInvoiceDto>> GetOpenInvoicesAsync(Guid customerId, PaymentDirection direction);
    Task<IReadOnlyList<CustomerBalanceDto>> GetBalancesAsync();
    Task<CustomerStatementDto> GetStatementAsync(Guid customerId);

    /// <summary>Açık alacak/borçların vade yaşlandırması.</summary>
    Task<AgingReportDto> GetAgingAsync(PaymentDirection direction, DateTime? asOf = null);
}
