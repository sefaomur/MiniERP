using MiniERP.Domain.Entities;

namespace MiniERP.Application.Services.Interfaces;

public interface ILotStockService
{
    /// <summary>Giriş: TrackLots ise lot zorunlu; CurrentStock artar.</summary>
    Task ApplyEntryAsync(Product product, StockMovement movement, string? lotNumber, DateTime? expiryDate = null);

    /// <summary>
    /// Çıkış. consumeReservation=false: ATP (Quantity - Reserved) kontrolü.
    /// consumeReservation=true: rezervasyonu da düşürür (sipariş sevk onayı).
    /// </summary>
    Task ApplyIssueAsync(Product product, StockMovement movement, string? lotNumber = null, bool consumeReservation = false);

    /// <summary>Onaylı sipariş için soft rezervasyon (ATP düşer, fiziksel stok düşmez).</summary>
    Task ReserveAsync(Product product, Guid warehouseId, int quantity);

    /// <summary>İptal / unfulfill: rezervasyonu geri verir.</summary>
    Task ReleaseAsync(Product product, Guid warehouseId, int quantity);

    /// <summary>Hareket silinirken lot ve CurrentStock tersine çevrilir. Movement.Lots dolu olmalı.</summary>
    Task ReverseAsync(Product product, StockMovement movement);
}
