using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Common.Interfaces;

public interface IPaymentRepository
{
    Task<IReadOnlyList<Payment>> GetAllAsync();
    Task<Payment?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<Payment>> GetByCustomerAsync(Guid customerId);
    Task<IReadOnlyList<Payment>> GetByAccountAsync(Guid accountId, DateTime? throughDate = null);
    Task<decimal> GetAccountBalanceAsync(Guid accountId, DateTime? throughDate = null);
    Task AddAsync(Payment payment);
    void Remove(Payment payment);
}
