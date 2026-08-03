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
    private readonly IPurchaseOrderRepository _purchaseOrderRepository;
    private readonly IProductionOrderRepository _productionOrderRepository;
    private readonly IWarehouseService _warehouseService;

    public PlanningService(
        ISalesOrderRepository salesOrderRepository,
        IProductRepository productRepository,
        IBomRepository bomRepository,
        IProductStockRepository stockRepository,
        IPurchaseOrderRepository purchaseOrderRepository,
        IProductionOrderRepository productionOrderRepository,
        IWarehouseService warehouseService)
    {
        _salesOrderRepository = salesOrderRepository;
        _productRepository = productRepository;
        _bomRepository = bomRepository;
        _stockRepository = stockRepository;
        _purchaseOrderRepository = purchaseOrderRepository;
        _productionOrderRepository = productionOrderRepository;
        _warehouseService = warehouseService;
    }

    /// <summary>Stok ve açık tedarikten karşılanan miktar; eksik hesabı ikisinin toplamına göre yapılır.</summary>
    private readonly record struct Allocation(int FromStock, int FromIncoming)
    {
        public int Total => FromStock + FromIncoming;
    }

    public async Task<PlanningResultDto> GetSuggestionsAsync()
    {
        var orders = (await _salesOrderRepository.GetAllAsync())
            .Where(o => o.Status is SalesOrderStatus.Draft or SalesOrderStatus.Confirmed)
            .ToList();

        // Plan çalışması boyunca ATP'yi tüketerek çift sayımı önler
        var remainingAtp = new Dictionary<(Guid ProductId, Guid WarehouseId), int>();
        var openProductionOrders = await GetOpenProductionOrdersAsync();
        var incoming = await BuildIncomingSupplyAsync(openProductionOrders);
        var produceAgg = new Dictionary<(Guid ProductId, Guid WarehouseId), PlanningSuggestionDto>();
        var purchaseAgg = new Dictionary<(Guid ProductId, Guid WarehouseId), PlanningSuggestionDto>();

        // Açık üretim emirlerinin bileşen ihtiyacı satış siparişlerinden önce mahsup edilir;
        // aksi halde serbest ATP fazla görünür ve aynı hammaddeler satış için yeniden önerilir.
        await ApplyOpenProductionComponentDemandAsync(
            openProductionOrders,
            produceAgg,
            purchaseAgg,
            remainingAtp,
            incoming);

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

                var allocation = await AllocateAsync(
                    remainingAtp, incoming, product.Id, warehouseId, line.Quantity, line.ReservedQuantity);
                var shortage = Math.Max(0, line.Quantity - allocation.Total);
                if (shortage <= 0)
                    continue;

                await ProcessShortageAsync(
                    produceAgg,
                    purchaseAgg,
                    remainingAtp,
                    incoming,
                    product,
                    shortage,
                    required: line.Quantity,
                    availableBefore: allocation.FromStock,
                    incomingUsed: allocation.FromIncoming,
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

    private async Task<List<ProductionOrder>> GetOpenProductionOrdersAsync() =>
        (await _productionOrderRepository.GetAllAsync())
            .Where(o => o.Status is ProductionOrderStatus.Draft
                or ProductionOrderStatus.Released
                or ProductionOrderStatus.InProgress)
            .ToList();

    /// <summary>
    /// Açık satın alma ve üretim emirlerinin henüz teslim alınmamış kısmı planlanan tedariktir;
    /// mahsup edilmezse MRP aynı eksiği her çalıştırmada yeniden önerir.
    /// </summary>
    private async Task<Dictionary<(Guid ProductId, Guid WarehouseId), int>> BuildIncomingSupplyAsync(
        IReadOnlyList<ProductionOrder> openProductionOrders)
    {
        var incoming = new Dictionary<(Guid ProductId, Guid WarehouseId), int>();

        var purchaseOrders = (await _purchaseOrderRepository.GetAllAsync())
            .Where(o => o.Status is PurchaseOrderStatus.Draft
                or PurchaseOrderStatus.Confirmed
                or PurchaseOrderStatus.PartiallyReceived
                or PurchaseOrderStatus.AwaitingWarehouse);

        foreach (var order in purchaseOrders)
        {
            var warehouseId = await _warehouseService.ResolveWarehouseIdAsync(order.WarehouseId);
            foreach (var line in order.Lines)
            {
                // Depo onayı bekleyen miktar da henüz stokta değildir; "yolda" sayılır.
                if (line.NotYetStockedQuantity <= 0)
                    continue;
                var key = (line.ProductId, warehouseId);
                incoming[key] = incoming.GetValueOrDefault(key) + line.NotYetStockedQuantity;
            }
        }

        if (openProductionOrders.Count > 0)
        {
            // Üretim emrinde depo alanı yok; mamül varsayılan depoya girer.
            var outputWarehouseId = await _warehouseService.ResolveWarehouseIdAsync(null);
            foreach (var order in openProductionOrders)
            {
                var remaining = RemainingFinishedQuantity(order);
                if (remaining <= 0)
                    continue;
                var key = (order.ProductId, outputWarehouseId);
                incoming[key] = incoming.GetValueOrDefault(key) + remaining;
            }
        }

        return incoming;
    }

    /// <summary>
    /// Açık üretim emirlerinin henüz tamamlanmamış kısmı için bileşen ihtiyacını ATP'den düşer;
    /// eksik kalanı satın alma / üretim önerisine çevirir.
    /// </summary>
    private async Task ApplyOpenProductionComponentDemandAsync(
        IReadOnlyList<ProductionOrder> openProductionOrders,
        Dictionary<(Guid, Guid), PlanningSuggestionDto> produceAgg,
        Dictionary<(Guid, Guid), PlanningSuggestionDto> purchaseAgg,
        Dictionary<(Guid, Guid), int> remainingAtp,
        Dictionary<(Guid, Guid), int> incoming)
    {
        if (openProductionOrders.Count == 0)
            return;

        var warehouseId = await _warehouseService.ResolveWarehouseIdAsync(null);
        var warehouse = await _warehouseService.GetByIdAsync(warehouseId);

        foreach (var order in openProductionOrders)
        {
            var produced = FinishedQuantity(order);
            if (order.Quantity <= produced || order.Lines.Count == 0)
                continue;

            var parent = order.Product
                ?? await _productRepository.GetByIdAsync(order.ProductId);

            foreach (var line in order.Lines)
            {
                var componentNeed = ComponentIssueForProgress(
                    line.QuantityPerUnit, produced, order.Quantity);
                if (componentNeed <= 0)
                    continue;

                var component = line.ComponentProduct
                    ?? await _productRepository.GetByIdAsync(line.ComponentProductId);
                if (component == null)
                    continue;

                var allocation = await AllocateAsync(
                    remainingAtp, incoming, component.Id, warehouseId, componentNeed, ownReserved: 0);
                var shortage = Math.Max(0, componentNeed - allocation.Total);
                if (shortage <= 0)
                    continue;

                await ProcessShortageAsync(
                    produceAgg,
                    purchaseAgg,
                    remainingAtp,
                    incoming,
                    component,
                    shortage,
                    required: componentNeed,
                    availableBefore: allocation.FromStock,
                    incomingUsed: allocation.FromIncoming,
                    warehouseId,
                    warehouse?.Name,
                    order.SalesOrderId,
                    order.SalesOrder?.OrderNumber,
                    parent,
                    depth: 1,
                    visited: new HashSet<Guid>());
            }
        }
    }

    private async Task ProcessShortageAsync(
        Dictionary<(Guid, Guid), PlanningSuggestionDto> produceAgg,
        Dictionary<(Guid, Guid), PlanningSuggestionDto> purchaseAgg,
        Dictionary<(Guid, Guid), int> remainingAtp,
        Dictionary<(Guid, Guid), int> incoming,
        Product product,
        int shortage,
        int required,
        int availableBefore,
        int incomingUsed,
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
                IncomingQty = incomingUsed,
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
                var componentAllocation = await AllocateAsync(
                    remainingAtp, incoming, component.Id, warehouseId, componentNeed, ownReserved: 0);
                var componentShortage = Math.Max(0, componentNeed - componentAllocation.Total);
                if (componentShortage <= 0)
                    continue;

                await ProcessShortageAsync(
                    produceAgg,
                    purchaseAgg,
                    remainingAtp,
                    incoming,
                    component,
                    componentShortage,
                    componentNeed,
                    componentAllocation.FromStock,
                    componentAllocation.FromIncoming,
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
                IncomingQty = incomingUsed,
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
    /// Serbest ATP + satırın kendi rezervasyonu kadar karşılar; kalan ihtiyacı açık tedarikten
    /// mahsup eder. Her iki havuz da plan içinde tüketilir.
    /// </summary>
    private async Task<Allocation> AllocateAsync(
        Dictionary<(Guid, Guid), int> remainingAtp,
        Dictionary<(Guid, Guid), int> incoming,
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
        stillNeed -= fromFree;

        var fromIncoming = 0;
        if (stillNeed > 0 && incoming.TryGetValue(key, out var planned) && planned > 0)
        {
            fromIncoming = Math.Min(planned, stillNeed);
            incoming[key] = planned - fromIncoming;
        }

        return new Allocation(fromOwn + fromFree, fromIncoming);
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
            existing.IncomingQty += suggestion.IncomingQty;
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

    private static int FinishedQuantity(ProductionOrder order) =>
        order.Operations
            .OrderBy(o => o.Sequence)
            .LastOrDefault()?.CompletedQuantity ?? 0;

    private static int RemainingFinishedQuantity(ProductionOrder order) =>
        Math.Max(0, order.Quantity - FinishedQuantity(order));

    /// <summary>
    /// Kesirli reçetelerde parçalı bildirimin toplam sarfiyatı, kümülatif Ceiling farkına göre hesaplanır
    /// (ProductionOrderService ile aynı formül).
    /// </summary>
    private static int ComponentIssueForProgress(decimal quantityPerUnit, int finishedBefore, int finishedAfter)
    {
        if (finishedAfter <= finishedBefore || quantityPerUnit <= 0)
            return 0;

        var before = (int)Math.Ceiling(quantityPerUnit * finishedBefore);
        var after = (int)Math.Ceiling(quantityPerUnit * finishedAfter);
        return Math.Max(0, after - before);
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
