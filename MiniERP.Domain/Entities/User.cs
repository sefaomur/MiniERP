using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

public class User : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    
    // Şifreleri ASLA düz metin olarak veritabanında tutmayız, "Hash"leyerek (şifreleyerek) saklayacağız.
    public string PasswordHash { get; set; } = string.Empty;
    
    // Kullanıcının yetkisi (Örn: "Admin", "Personel")
    public string Role { get; set; } = "User";
}