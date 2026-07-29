using MiniERP.Application.DTOs.Payment;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services.Interfaces;

public interface IPaymentService
{
    Task<IReadOnlyList<PaymentDto>> GetAllAsync();
    Task<PaymentDto?> GetByIdAsync(Guid id);
    Task<PaymentDto> CreateAsync(CreatePaymentDto dto);
    Task DeleteAsync(Guid id);

    Task<IReadOnlyList<OpenInvoiceDto>> GetOpenInvoicesAsync(Guid customerId, PaymentDirection direction);
    Task<IReadOnlyList<CustomerBalanceDto>> GetBalancesAsync();
    Task<CustomerStatementDto> GetStatementAsync(Guid customerId);
}
