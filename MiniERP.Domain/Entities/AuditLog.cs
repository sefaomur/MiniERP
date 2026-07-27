using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

/// <summary>Kim / ne zaman / hangi belge üzerinde ne yaptı.</summary>
public class AuditLog : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public Guid? UserId { get; set; }
    public string? UserEmail { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public string? EntityNumber { get; set; }
    public string Summary { get; set; } = string.Empty;
}
