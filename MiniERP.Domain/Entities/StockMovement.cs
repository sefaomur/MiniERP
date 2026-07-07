using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities;

public class StockMovement : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    // Hangi ürünün stoğu değişiyor?
    public Guid ProductId { get; set; }
    
    // Ürün tablosuyla bağlantı (Navigation Property)
    public Product? Product { get; set; }

    // İşlem Tipi: Giriş mi Çıkış mı?
    public MovementType Type { get; set; }

    // Kaç adet girildi/çıkıldı?
    public int Quantity { get; set; }

    // İşlemle ilgili not (Örn: "Fatura No: 123", "Sayım düzeltmesi")
    public string? Description { get; set; }
}