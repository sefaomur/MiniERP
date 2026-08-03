using MiniERP.Domain.Entities;

namespace MiniERP.Application.Common.Interfaces;

public interface IWorkCenterRepository
{
    Task<IReadOnlyList<WorkCenter>> GetAllAsync();
    Task<WorkCenter?> GetByIdAsync(Guid id);
    Task<WorkCenter?> GetByCodeAsync(string code);
    Task AddAsync(WorkCenter workCenter);
    void Update(WorkCenter workCenter);
    void Delete(WorkCenter workCenter);
}
