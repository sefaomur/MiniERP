using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Planning;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class PlanningService : IPlanningService
{
    private const int MaxBomDepth = 5;

    private readonly ISalesOrderRepository _salesOrderRepository;
    private readonly IProductRepository _productRepository;
    private readonly IBomRepository _bomRepository;
    private readonly IProductStockRepository _stockRepository;
    private readonly IWarehouseService _warehouseService;

    public PlanningService(
        ISalesOrderRepository salesOrderRepository,
        IProductRepository productRepository,
        IBomRepository bomRepository,
        IProductStockRepository stockRepository,
        IWarehouseService warehouseService)
    {
        _salesOrderRepository = salesOrderRepository;
        _productRepository = productRepository;
        _bomRepository = bomRepository;
        _stockRepository = stockRepository;
        _warehouseService = warehouseService;
    }

    public async Task<PlanningResultDto> GetSuggestionsAsync()
    {
        var orders = (await _salesOrderRepository.GetAllAsync())
            .Where(o => o.Status is SalesOrderStatus.Draft or SalesOrderStatus.Confirmed)
            .ToList();

        // Plan çalışması boyunca ATP'yi tüketerek çift sayımı önler
        var remainingAtp = new Dictionary<(Guid ProductId, Guid WarehouseId), int>();
        var produceAgg = new Dictionary<(Guid ProductId, Guid WarehouseId), PlanningSuggestionDto>();
        var purchaseAgg = new Dictionary<(Guid ProductId, Guid WarehouseId), PlanningSuggestionDto>();

        foreach (var order in orders)
        {
            var warehouseId = await _warehouseService.ResolveWarehouseIdAsync(order.WarehouseId);
            var warehouse = await _warehouseService.GetByIdAsync(warehouseId);

            foreach (var line in order.Lines)
            {
                var product = line.Product
                    ?? await _productRepository.GetByIdAsync(line.ProductId);
                if (product == null)
                    continue;

                var available = await AllocateAsync(
                    remainingAtp, product.Id, warehouseId, line.Quantity, line.ReservedQuantity);
                var shortage = Math.Max(0, line.Quantity - available);
                if (shortage <= 0)
                    continue;

                await ProcessShortageAsync(
                    produceAgg,
                    purchaseAgg,
                    remainingAtp,
                    product,
                    shortage,
                    required: line.Quantity,
                    availableBefore: available,
                    warehouseId,
                    warehouse?.Name,
                    order.Id,
                    order.OrderNumber,
                    parent: null,
                    depth: 0,
                    visited: new HashSet<Guid>());
            }
        }

        var suggestions = produceAgg.Values
            .Concat(purchaseAgg.Values)
            .OrderBy(s => s.Depth)
            .ThenBy(s => s.Action)
            .ThenBy(s => s.ProductName)
            .ToList();

        return new PlanningResultDto
        {
            GeneratedAt = DateTime.UtcNow,
            SalesOrderCount = orders.Count,
            Suggestions = suggestions
        };
    }

    private async Task ProcessShortageAsync(
        Dictionary<(Guid, Guid), PlanningSuggestionDto> produceAgg,
        Dictionary<(Guid, Guid), PlanningSuggestionDto> purchaseAgg,
        Dictionary<(Guid, Guid), int> remainingAtp,
        Product product,
        int shortage,
        int required,
        int availableBefore,
        Guid warehouseId,
        string? warehouseName,
        Guid? salesOrderId,
        string? salesOrderNumber,
        Product? parent,
        int depth,
        HashSet<Guid> visited)
    {
        if (shortage <= 0 || depth > MaxBomDepth)
            return;

        var bom = await _bomRepository.GetByProductIdAsync(product.Id);
        var canProduce = bom != null
            && bom.Lines.Count > 0
            && bom.Operations.Count > 0
            && product.ProductType is ProductType.SemiFinished or ProductType.Finished;

        if (canProduce)
        {
            AddOrMerge(produceAgg, new PlanningSuggestionDto
            {
                Action = PlanningAction.Produce,
                ProductId = product.Id,
                ProductName = product.Name,
                Sku = product.Sku,
                ProductType = product.ProductType,
                Quantity = shortage,
                RequiredQty = required,
                AvailableQty = availableBefore,
                WarehouseId = warehouseId,
                WarehouseName = warehouseName,
                SalesOrderId = salesOrderId,
                SalesOrderNumber = salesOrderNumber,
                ParentProductId = parent?.Id,
                ParentProductName = parent?.Name,
                Depth = depth
            }, warehouseId);

            if (!visited.Add(product.Id))
                return;

            foreach (var bomLine in bom!.Lines)
            {
                var component = bomLine.ComponentProduct
                    ?? await _productRepository.GetByIdAsync(bomLine.ComponentProductId);
                if (component == null)
                    continue;

                var componentNeed = CeilingMul(bomLine.Quantity, shortage);
                var componentAvailable = await AllocateAsync(
                    remainingAtp, component.Id, warehouseId, componentNeed, ownReserved: 0);
                var componentShortage = Math.Max(0, componentNeed - componentAvailable);
                if (componentShortage <= 0)
                    continue;

                await ProcessShortageAsync(
                    produceAgg,
                    purchaseAgg,
                    remainingAtp,
                    component,
                    componentShortage,
                    componentNeed,
                    componentAvailable,
                    warehouseId,
                    warehouseName,
                    salesOrderId,
                    salesOrderNumber,
                    product,
                    depth + 1,
                    new HashSet<Guid>(visited));
            }
        }
        else
        {
            AddOrMerge(purchaseAgg, new PlanningSuggestionDto
            {
                Action = PlanningAction.Purchase,
                ProductId = product.Id,
                ProductName = product.Name,
                Sku = product.Sku,
                ProductType = product.ProductType,
                Quantity = shortage,
                RequiredQty = required,
                AvailableQty = availableBefore,
                WarehouseId = warehouseId,
                WarehouseName = warehouseName,
                SalesOrderId = salesOrderId,
                SalesOrderNumber = salesOrderNumber,
                ParentProductId = parent?.Id,
                ParentProductName = parent?.Name,
                Depth = depth
            }, warehouseId);
        }
    }

    /// <summary>
    /// Serbest ATP + satırın kendi rezervasyonu kadar karşılar; serbest stoku plan içinde tüketir.
    /// </summary>
    private async Task<int> AllocateAsync(
        Dictionary<(Guid, Guid), int> remainingAtp,
        Guid productId,
        Guid warehouseId,
        int demand,
        int ownReserved)
    {
        var key = (productId, warehouseId);
        if (!remainingAtp.TryGetValue(key, out var free))
        {
            var balance = await _stockRepository.GetAsync(productId, warehouseId);
            free = (balance?.Quantity ?? 0) - (balance?.ReservedQuantity ?? 0);
            remainingAtp[key] = free;
        }

        var fromOwn = Math.Min(ownReserved, demand);
        var stillNeed = demand - fromOwn;
        var fromFree = Math.Min(free, stillNeed);
        remainingAtp[key] = free - fromFree;
        return fromOwn + fromFree;
    }

    private static void AddOrMerge(
        Dictionary<(Guid, Guid), PlanningSuggestionDto> map,
        PlanningSuggestionDto suggestion,
        Guid warehouseId)
    {
        var key = (suggestion.ProductId, warehouseId);
        if (map.TryGetValue(key, out var existing))
        {
            existing.Quantity += suggestion.Quantity;
            existing.RequiredQty += suggestion.RequiredQty;
            if (existing.SalesOrderId == null && suggestion.SalesOrderId != null)
            {
                existing.SalesOrderId = suggestion.SalesOrderId;
                existing.SalesOrderNumber = suggestion.SalesOrderNumber;
            }
            if (existing.Depth > suggestion.Depth)
                existing.Depth = suggestion.Depth;
            return;
        }

        map[key] = suggestion;
    }

    private static int CeilingMul(decimal qtyPerUnit, int produceQty)
    {
        if (qtyPerUnit <= 0 || produceQty <= 0)
            return 0;
        var raw = qtyPerUnit * produceQty;
        var ceil = (int)Math.Ceiling(raw);
        return Math.Max(1, ceil);
    }
}
