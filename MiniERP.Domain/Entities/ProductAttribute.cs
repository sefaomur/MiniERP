using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

public class ProductAttribute : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty; 
    public string Version { get; set; } = "v1"; // Versiyonlama (Örn: v1, v2)
    public bool IsActive { get; set; } = true;
}