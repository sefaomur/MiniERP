using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

public class Warehouse : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
}
