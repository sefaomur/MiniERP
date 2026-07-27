using MiniERP.Domain.Entities;

namespace MiniERP.Application.Common.Interfaces;

public interface IOperationRepository
{
    Task<IEnumerable<Operation>> GetAllAsync();
    Task<Operation?> GetByIdAsync(Guid id);
    Task AddAsync(Operation operation);
    void Update(Operation operation);
    void Delete(Operation operation);
    Task<bool> SaveChangesAsync();
}
