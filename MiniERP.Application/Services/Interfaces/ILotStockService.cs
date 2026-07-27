using MiniERP.Domain.Entities;

namespace MiniERP.Application.Services.Interfaces;

public interface ILotStockService
{
    /// <summary>Giriş: TrackLots ise lot zorunlu; CurrentStock artar.</summary>
    Task ApplyEntryAsync(Product product, StockMovement movement, string? lotNumber, DateTime? expiryDate = null);

    /// <summary>Çıkış: TrackLots ise FEFO (veya belirtilen lot); CurrentStock azalır.</summary>
    Task ApplyIssueAsync(Product product, StockMovement movement, string? lotNumber = null);

    /// <summary>Hareket silinirken lot ve CurrentStock tersine çevrilir. Movement.Lots dolu olmalı.</summary>
    Task ReverseAsync(Product product, StockMovement movement);
}
