using MiniERP.Domain.Entities;

namespace MiniERP.Application.Common.Interfaces;

public interface IPaymentRepository
{
    Task<IReadOnlyList<Payment>> GetAllAsync();
    Task<Payment?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<Payment>> GetByCustomerAsync(Guid customerId);
    Task AddAsync(Payment payment);
    void Remove(Payment payment);
}
