using MiniERP.Domain.Entities;

namespace MiniERP.Application.Common.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByIdAsync(Guid id);
    Task<IReadOnlyList<User>> GetAllAsync();
    Task<int> CountActiveAdminsAsync();
    Task AddAsync(User user);
    void Update(User user);
    Task<bool> SaveChangesAsync();
}
