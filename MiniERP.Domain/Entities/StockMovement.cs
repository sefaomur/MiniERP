using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities;

public class StockMovement : BaseEntity, IMustHaveTenant
{
    public string TenantId { get; set; } = string.Empty;

    // 1. Hangi Ürün/Varyant işlem görüyor?
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }

    // 2. Bu işlem hangi Cari ile yapıldı? (İsteğe bağlı, sayım firesi falan olabilir diye nullable yapıyoruz)
    public Guid? CustomerId { get; set; }
    public Customer? Customer { get; set; }

    // 3. İşlem Detayları
    public StockMovementType Type { get; set; } // Giriş mi Çıkış mı?
    public int Quantity { get; set; } // Adet
    public decimal UnitPrice { get; set; } // O anki işlem fiyatı (Geçmişe dönük raporlama için çok önemli!)
    public string? Description { get; set; } // İrsaliye no, notlar vs.
}