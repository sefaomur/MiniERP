using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

public class Category : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    // Bir kategorinin birden fazla ürünü olabilir (Bire-Çok İlişki)
    public ICollection<Product> Products { get; set; } = new List<Product>();
}