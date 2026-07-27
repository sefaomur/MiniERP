using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

public class User : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    /// <summary>RoleNames sabitlerinden biri.</summary>
    public string Role { get; set; } = "Admin";
    public bool IsActive { get; set; } = true;
}
