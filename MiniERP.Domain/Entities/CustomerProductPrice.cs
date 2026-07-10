using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities;

public class CustomerProductPrice : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    // Hangi Müşteri/Cari?
    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }

    // Hangi Ürün?
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }

    // Bu müşteriye özel uygulanan fiyat
    public decimal SpecialPrice { get; set; }
}