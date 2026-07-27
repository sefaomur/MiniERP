using MiniERP.Application.DTOs.Audit;

namespace MiniERP.Application.Services.Interfaces;

public interface IAuditService
{
    /// <summary>Audit kaydı ekler; kalıcılık çağıranın SaveChanges ile yapılır.</summary>
    Task LogAsync(string action, string entityType, Guid? entityId, string? entityNumber, string summary);

    Task<IReadOnlyList<AuditLogDto>> GetRecentAsync(int take = 100);
}
