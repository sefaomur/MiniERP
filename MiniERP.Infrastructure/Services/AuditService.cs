using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Audit;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Infrastructure.Persistence;

namespace MiniERP.Infrastructure.Services;

public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;

    public AuditService(ApplicationDbContext context, ICurrentUserService currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    public async Task LogAsync(
        string action,
        string entityType,
        Guid? entityId,
        string? entityNumber,
        string summary)
    {
        await _context.AuditLogs.AddAsync(new AuditLog
        {
            UserId = _currentUser.UserId,
            UserEmail = _currentUser.Email,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            EntityNumber = entityNumber,
            Summary = summary
        });
    }

    public async Task<IReadOnlyList<AuditLogDto>> GetRecentAsync(int take = 100)
    {
        take = Math.Clamp(take, 1, 500);
        return await _context.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAt)
            .Take(take)
            .Select(a => new AuditLogDto
            {
                Id = a.Id,
                UserId = a.UserId,
                UserEmail = a.UserEmail,
                Action = a.Action,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                EntityNumber = a.EntityNumber,
                Summary = a.Summary,
                CreatedAt = a.CreatedAt
            })
            .ToListAsync();
    }
}
