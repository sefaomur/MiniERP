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
    private readonly IProductStockRepository _stockRepository;

    public LotStockService(
        IInventoryLotRepository lotRepository,
        IProductRepository productRepository,
        IProductStockRepository stockRepository)
    {
        _lotRepository = lotRepository;
        _productRepository = productRepository;
        _stockRepository = stockRepository;
    }

    public async Task ApplyEntryAsync(Product product, StockMovement movement, string? lotNumber, DateTime? expiryDate = null)
    {
        if (movement.Quantity <= 0)
            throw new BusinessRuleException("Giriş miktarı 0'dan büyük olmalıdır.");
        EnsureWarehouse(movement);

        var balance = await GetOrCreateBalanceAsync(product.Id, movement.WarehouseId);

        if (!product.TrackLots)
        {
            balance.Quantity += movement.Quantity;
            product.CurrentStock += movement.Quantity;
            _productRepository.Update(product);
            return;
        }

        if (string.IsNullOrWhiteSpace(lotNumber))
            throw new BusinessRuleException($"Lot takibi açık ürün için lot numarası zorunlu: {product.Name}");

        var normalized = lotNumber.Trim();
        var lot = await _lotRepository.GetByProductWarehouseAndLotAsync(product.Id, movement.WarehouseId, normalized);
        if (lot == null)
        {
            lot = new InventoryLot
            {
                ProductId = product.Id,
                WarehouseId = movement.WarehouseId,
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

        balance.Quantity += movement.Quantity;
        product.CurrentStock += movement.Quantity;
        _productRepository.Update(product);
    }

    public async Task ApplyIssueAsync(Product product, StockMovement movement, string? lotNumber = null, bool consumeReservation = false)
    {
        if (movement.Quantity <= 0)
            throw new BusinessRuleException("Çıkış miktarı 0'dan büyük olmalıdır.");
        EnsureWarehouse(movement);

        var balance = await GetOrCreateBalanceAsync(product.Id, movement.WarehouseId);
        if (balance.Quantity < movement.Quantity)
            throw new BusinessRuleException(
                $"Yetersiz depo stoğu! Ürün: {product.Name} (Depo stoğu: {balance.Quantity}, İstenen: {movement.Quantity})");

        if (consumeReservation)
        {
            if (balance.ReservedQuantity < movement.Quantity)
                throw new BusinessRuleException(
                    $"Yetersiz rezervasyon! Ürün: {product.Name} (Rezerve: {balance.ReservedQuantity}, İstenen: {movement.Quantity})");
        }
        else
        {
            var available = balance.Quantity - balance.ReservedQuantity;
            if (available < movement.Quantity)
                throw new BusinessRuleException(
                    $"Yetersiz serbest stok (ATP)! Ürün: {product.Name} (Serbest: {available}, İstenen: {movement.Quantity})");
        }

        if (!product.TrackLots)
        {
            balance.Quantity -= movement.Quantity;
            if (consumeReservation)
                balance.ReservedQuantity -= movement.Quantity;
            product.CurrentStock -= movement.Quantity;
            _productRepository.Update(product);
            return;
        }

        if (!string.IsNullOrWhiteSpace(lotNumber))
        {
            var lot = await _lotRepository.GetByProductWarehouseAndLotAsync(
                product.Id, movement.WarehouseId, lotNumber.Trim());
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
            var lots = await _lotRepository.GetAvailableFefoAsync(product.Id, movement.WarehouseId);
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

        balance.Quantity -= movement.Quantity;
        if (consumeReservation)
            balance.ReservedQuantity -= movement.Quantity;
        product.CurrentStock -= movement.Quantity;
        _productRepository.Update(product);
    }

    public async Task ReserveAsync(Product product, Guid warehouseId, int quantity)
    {
        if (quantity <= 0)
            throw new BusinessRuleException("Rezervasyon miktarı 0'dan büyük olmalıdır.");
        if (warehouseId == Guid.Empty)
            throw new BusinessRuleException("Rezervasyon için depo seçilmelidir.");

        var balance = await GetOrCreateBalanceAsync(product.Id, warehouseId);
        var available = balance.Quantity - balance.ReservedQuantity;
        if (available < quantity)
            throw new BusinessRuleException(
                $"Yetersiz ATP! Ürün: {product.Name} (Serbest: {available}, İstenen: {quantity})");

        balance.ReservedQuantity += quantity;
    }

    public async Task ReleaseAsync(Product product, Guid warehouseId, int quantity)
    {
        if (quantity <= 0)
            return;
        if (warehouseId == Guid.Empty)
            throw new BusinessRuleException("Rezervasyon serbest bırakmak için depo seçilmelidir.");

        var balance = await GetOrCreateBalanceAsync(product.Id, warehouseId);
        if (balance.ReservedQuantity < quantity)
            throw new BusinessRuleException(
                $"Rezervasyon tutarsız: {product.Name} (Rezerve: {balance.ReservedQuantity}, Serbest bırakılacak: {quantity})");

        balance.ReservedQuantity -= quantity;
    }

    public async Task ReverseAsync(Product product, StockMovement movement)
    {
        EnsureWarehouse(movement);
        var balance = await GetOrCreateBalanceAsync(product.Id, movement.WarehouseId);

        if (movement.Type == StockMovementType.Entry)
        {
            if (balance.Quantity < movement.Quantity || product.CurrentStock < movement.Quantity)
                throw new BusinessRuleException(
                    $"Stok geri alınamıyor. Ürün: {product.Name} (Depo: {balance.Quantity}, Geri: {movement.Quantity})");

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

            balance.Quantity -= movement.Quantity;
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

            balance.Quantity += movement.Quantity;
            product.CurrentStock += movement.Quantity;
        }

        _productRepository.Update(product);
    }

    private static void EnsureWarehouse(StockMovement movement)
    {
        if (movement.WarehouseId == Guid.Empty)
            throw new BusinessRuleException("Stok hareketi için depo seçilmelidir.");
    }

    private async Task<ProductStock> GetOrCreateBalanceAsync(Guid productId, Guid warehouseId)
    {
        var balance = await _stockRepository.GetAsync(productId, warehouseId);
        if (balance != null)
            return balance;

        balance = new ProductStock
        {
            ProductId = productId,
            WarehouseId = warehouseId,
            Quantity = 0
        };
        await _stockRepository.AddAsync(balance);
        return balance;
    }
}
