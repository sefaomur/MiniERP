using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Infrastructure.Persistence.Repositories;

public class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;

    public UserRepository(ApplicationDbContext context) => _context = context;

    public async Task<User?> GetByEmailAsync(string email) =>
        await _context.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Email == email);

    public async Task<User?> GetByIdAsync(Guid id) =>
        await _context.Users.FirstOrDefaultAsync(u => u.Id == id);

    public async Task<IReadOnlyList<User>> GetAllAsync() =>
        await _context.Users.OrderBy(u => u.FullName).ToListAsync();

    public async Task<int> CountActiveAdminsAsync() =>
        await _context.Users.CountAsync(u => u.IsActive && u.Role == RoleNames.Admin);

    public async Task AddAsync(User user) => await _context.Users.AddAsync(user);

    public void Update(User user) => _context.Users.Update(user);

    public async Task<bool> SaveChangesAsync() => await _context.SaveChangesAsync() > 0;
}
