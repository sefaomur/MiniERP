using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities;

public class Warehouse : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public WarehouseKind Kind { get; set; } = WarehouseKind.Storage;
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
}
