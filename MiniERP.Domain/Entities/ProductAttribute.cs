using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

public class ProductAttribute : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty; 
    public bool IsActive { get; set; } = true;
}