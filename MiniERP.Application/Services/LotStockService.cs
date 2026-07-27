using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class LotStockService : ILotStockService
{
    private readonly IInventoryLotRepository _lotRepository;
    private readonly IProductRepository _productRepository;

    public LotStockService(IInventoryLotRepository lotRepository, IProductRepository productRepository)
    {
        _lotRepository = lotRepository;
        _productRepository = productRepository;
    }

    public async Task ApplyEntryAsync(Product product, StockMovement movement, string? lotNumber, DateTime? expiryDate = null)
    {
        if (movement.Quantity <= 0)
            throw new BusinessRuleException("Giriş miktarı 0'dan büyük olmalıdır.");

        if (!product.TrackLots)
        {
            product.CurrentStock += movement.Quantity;
            _productRepository.Update(product);
            return;
        }

        if (string.IsNullOrWhiteSpace(lotNumber))
            throw new BusinessRuleException($"Lot takibi açık ürün için lot numarası zorunlu: {product.Name}");

        var normalized = lotNumber.Trim();
        var lot = await _lotRepository.GetByProductAndLotNumberAsync(product.Id, normalized);
        if (lot == null)
        {
            lot = new InventoryLot
            {
                ProductId = product.Id,
                LotNumber = normalized,
                Quantity = 0,
                ExpiryDate = expiryDate
            };
            await _lotRepository.AddAsync(lot);
        }
        else if (expiryDate.HasValue && lot.ExpiryDate != expiryDate)
        {
            lot.ExpiryDate = expiryDate;
        }

        lot.Quantity += movement.Quantity;
        movement.Lots.Add(new StockMovementLot
        {
            InventoryLot = lot,
            Quantity = movement.Quantity
        });

        product.CurrentStock += movement.Quantity;
        _productRepository.Update(product);
    }

    public async Task ApplyIssueAsync(Product product, StockMovement movement, string? lotNumber = null)
    {
        if (movement.Quantity <= 0)
            throw new BusinessRuleException("Çıkış miktarı 0'dan büyük olmalıdır.");

        if (product.CurrentStock < movement.Quantity)
            throw new BusinessRuleException(
                $"Yetersiz stok! Ürün: {product.Name} (Mevcut: {product.CurrentStock}, İstenen: {movement.Quantity})");

        if (!product.TrackLots)
        {
            product.CurrentStock -= movement.Quantity;
            _productRepository.Update(product);
            return;
        }

        if (!string.IsNullOrWhiteSpace(lotNumber))
        {
            var lot = await _lotRepository.GetByProductAndLotNumberAsync(product.Id, lotNumber.Trim());
            if (lot == null || lot.Quantity < movement.Quantity)
                throw new BusinessRuleException(
                    $"Yetersiz lot stoğu: {product.Name} / {lotNumber} (Mevcut: {lot?.Quantity ?? 0}, İstenen: {movement.Quantity})");

            lot.Quantity -= movement.Quantity;
            movement.Lots.Add(new StockMovementLot
            {
                InventoryLot = lot,
                Quantity = movement.Quantity
            });
        }
        else
        {
            var remaining = movement.Quantity;
            var lots = await _lotRepository.GetAvailableFefoAsync(product.Id);
            foreach (var lot in lots)
            {
                if (remaining <= 0)
                    break;
                var take = Math.Min(lot.Quantity, remaining);
                if (take <= 0)
                    continue;
                lot.Quantity -= take;
                movement.Lots.Add(new StockMovementLot
                {
                    InventoryLot = lot,
                    Quantity = take
                });
                remaining -= take;
            }

            if (remaining > 0)
                throw new BusinessRuleException(
                    $"Yetersiz lot stoğu (FEFO): {product.Name} (Eksik: {remaining})");
        }

        product.CurrentStock -= movement.Quantity;
        _productRepository.Update(product);
    }

    public Task ReverseAsync(Product product, StockMovement movement)
    {
        if (movement.Type == StockMovementType.Entry)
        {
            if (product.CurrentStock < movement.Quantity)
                throw new BusinessRuleException(
                    $"Stok geri alınamıyor. Ürün: {product.Name} (Mevcut: {product.CurrentStock}, Geri alınacak: {movement.Quantity})");

            if (product.TrackLots || movement.Lots.Count > 0)
            {
                foreach (var ml in movement.Lots)
                {
                    var lot = ml.InventoryLot;
                    if (lot == null)
                        throw new BusinessRuleException("Lot bilgisi eksik; hareket geri alınamıyor.");
                    if (lot.Quantity < ml.Quantity)
                        throw new BusinessRuleException(
                            $"Lot stoğu geri alınamıyor: {lot.LotNumber} (Mevcut: {lot.Quantity}, Geri: {ml.Quantity})");
                    lot.Quantity -= ml.Quantity;
                }
            }

            product.CurrentStock -= movement.Quantity;
        }
        else
        {
            if (product.TrackLots || movement.Lots.Count > 0)
            {
                foreach (var ml in movement.Lots)
                {
                    var lot = ml.InventoryLot;
                    if (lot == null)
                        throw new BusinessRuleException("Lot bilgisi eksik; hareket geri alınamıyor.");
                    lot.Quantity += ml.Quantity;
                }
            }

            product.CurrentStock += movement.Quantity;
        }

        _productRepository.Update(product);
        return Task.CompletedTask;
    }
}
