using MiniERP.Domain.Entities;

namespace MiniERP.Application.Common.Interfaces;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task AddAsync(User user);
    Task<bool> SaveChangesAsync();
}