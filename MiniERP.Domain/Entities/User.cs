using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

public class User : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "User";
}