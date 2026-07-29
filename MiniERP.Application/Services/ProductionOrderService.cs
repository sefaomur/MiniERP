using MiniERP.Application.Common;
using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.ProductionOrder;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;
using MiniERP.Domain.Enums;

namespace MiniERP.Application.Services;

public class ProductionOrderService : IProductionOrderService
{
    private readonly IProductionOrderRepository _orderRepository;
    private readonly IProductRepository _productRepository;
    private readonly IBomRepository _bomRepository;
    private readonly ISalesOrderRepository _salesOrderRepository;
    private readonly IStockMovementRepository _movementRepository;
    private readonly ILotStockService _lotStockService;
    private readonly IDocumentNumberService _documentNumbers;
    private readonly IAuditService _auditService;
    private readonly IWarehouseService _warehouseService;
    private readonly IUnitOfWork _unitOfWork;

    public ProductionOrderService(
        IProductionOrderRepository orderRepository,
        IProductRepository productRepository,
        IBomRepository bomRepository,
        ISalesOrderRepository salesOrderRepository,
        IStockMovementRepository movementRepository,
        ILotStockService lotStockService,
        IDocumentNumberService documentNumbers,
        IAuditService auditService,
        IWarehouseService warehouseService,
        IUnitOfWork unitOfWork)
    {
        _orderRepository = orderRepository;
        _productRepository = productRepository;
        _bomRepository = bomRepository;
        _salesOrderRepository = salesOrderRepository;
        _movementRepository = movementRepository;
        _lotStockService = lotStockService;
        _documentNumbers = documentNumbers;
        _auditService = auditService;
        _warehouseService = warehouseService;
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<ProductionOrderDto>> GetAllAsync()
    {
        var orders = await _orderRepository.GetAllAsync();
        return orders.Select(MapToDto);
    }

    public async Task<ProductionOrderDto?> GetByIdAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        return order == null ? null : MapToDto(order);
    }

    public async Task<ProductionOrderDto> CreateAsync(CreateProductionOrderDto dto)
    {
        var product = await _productRepository.GetByIdAsync(dto.ProductId);
        if (product == null)
            throw new NotFoundException("Ürün bulunamadı.");

        if (product.ProductType is not (ProductType.SemiFinished or ProductType.Finished))
            throw new BusinessRuleException("Yalnızca yarı mamül veya mamül için üretim emri oluşturulabilir.");

        var bom = await _bomRepository.GetByProductIdAsync(dto.ProductId);
        if (bom == null || bom.Lines.Count == 0)
            throw new BusinessRuleException("Bu ürün için reçete tanımlı değil.");

        if (bom.Operations.Count == 0)
            throw new BusinessRuleException("Üretim emri için reçetede en az bir operasyon tanımlı olmalıdır.");

        if (dto.SalesOrderId.HasValue)
        {
            var salesOrder = await _salesOrderRepository.GetByIdAsync(dto.SalesOrderId.Value);
            if (salesOrder == null)
                throw new NotFoundException("Satış siparişi bulunamadı.");
        }

        var orderedOps = bom.Operations.OrderBy(o => o.Sequence).ToList();

        var order = new ProductionOrder
        {
            OrderNumber = await _documentNumbers.NextAsync(DocumentTypes.ProductionOrder),
            ProductId = product.Id,
            Quantity = dto.Quantity,
            Status = ProductionOrderStatus.Draft,
            SalesOrderId = dto.SalesOrderId,
            Description = dto.Description,
            EstimatedDurationMinutes = orderedOps.Sum(o => o.DurationMinutes) * dto.Quantity,
            Lines = bom.Lines.Select(l =>
            {
                var required = (int)Math.Ceiling(l.Quantity * dto.Quantity);
                if (required < 1)
                    required = 1;
                return new ProductionOrderLine
                {
                    ComponentProductId = l.ComponentProductId,
                    ComponentProductName = l.ComponentProduct?.Name ?? "Bilinmiyor",
                    QuantityPerUnit = l.Quantity,
                    RequiredQuantity = required
                };
            }).ToList(),
            Operations = orderedOps.Select(o => new ProductionOrderOperation
            {
                OperationId = o.OperationId,
                OperationName = o.Operation?.Name ?? "Operasyon",
                Sequence = o.Sequence,
                DurationMinutes = o.DurationMinutes,
                CompletedQuantity = 0,
                Status = ProductionOrderOperationStatus.Pending
            }).ToList()
        };

        await _orderRepository.AddAsync(order);
        await _auditService.LogAsync(
            AuditActions.Created,
            AuditEntityTypes.ProductionOrder,
            order.Id,
            order.OrderNumber,
            $"Üretim emri oluşturuldu: {product.Name} x{dto.Quantity}");
        await _unitOfWork.SaveChangesAsync();

        var refreshed = await _orderRepository.GetByIdAsync(order.Id);
        return MapToDto(refreshed ?? order);
    }

    public async Task<ProductionOrderDto> ReleaseAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        if (order == null)
            throw new NotFoundException("Üretim emri bulunamadı.");

        if (order.Status != ProductionOrderStatus.Draft)
            throw new BusinessRuleException("Yalnızca taslak üretim emri serbest bırakılabilir.");

        if (order.Operations.Count == 0)
            throw new BusinessRuleException("Üretim emrinde operasyon adımı yok.");

        order.Status = ProductionOrderStatus.Released;
        await _auditService.LogAsync(
            AuditActions.Released,
            AuditEntityTypes.ProductionOrder,
            order.Id,
            order.OrderNumber,
            "Üretim emri serbest bırakıldı.");
        await _unitOfWork.SaveChangesAsync();

        return MapToDto(order);
    }

    public async Task<ProductionOrderDto> CompleteOperationAsync(
        Guid orderId,
        Guid operationId,
        CompleteProductionOperationDto dto)
    {
        if (dto.Quantity <= 0)
            throw new BusinessRuleException("Miktar 0'dan büyük olmalıdır.");

        var order = await _orderRepository.GetByIdAsync(orderId);
        if (order == null)
            throw new NotFoundException("Üretim emri bulunamadı.");

        if (order.Status is not (ProductionOrderStatus.Released or ProductionOrderStatus.InProgress))
            throw new BusinessRuleException("Yalnızca serbest veya devam eden üretim emrinde adım bildirilebilir.");

        var ops = order.Operations.OrderBy(o => o.Sequence).ToList();
        if (ops.Count == 0)
            throw new BusinessRuleException("Üretim emrinde operasyon adımı yok.");

        var targetIndex = ops.FindIndex(o => o.Id == operationId);
        if (targetIndex < 0)
            throw new NotFoundException("Operasyon adımı bulunamadı.");

        var target = ops[targetIndex];
        var maxAllowed = GetMaxAllowed(ops, targetIndex, order.Quantity);
        var remaining = maxAllowed - target.CompletedQuantity;
        if (remaining <= 0)
            throw new BusinessRuleException("Bu operasyon için bildirilebilecek miktar kalmadı.");

        if (dto.Quantity > remaining)
            throw new BusinessRuleException(
                $"En fazla {remaining} adet bildirilebilir (önceki adım / emir tavanı).");

        var isLast = targetIndex == ops.Count - 1;
        var delta = dto.Quantity;

        if (!isLast)
        {
            ApplyOperationProgress(target, delta, order.Quantity);
            order.Status = ProductionOrderStatus.InProgress;
            await _unitOfWork.SaveChangesAsync();
            return MapToDto(order);
        }

        if (order.Lines.Count == 0)
            throw new BusinessRuleException("Üretim emrinde bileşen satırı yok.");

        var finishedProduct = await _productRepository.GetByIdAsync(order.ProductId);
        if (finishedProduct == null)
            throw new NotFoundException("Üretilecek ürün bulunamadı.");

        var warehouseId = await _warehouseService.ResolveWarehouseIdAsync(null);

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var componentCostTotal = 0m;

            foreach (var line in order.Lines)
            {
                var finishedBefore = target.CompletedQuantity;
                var finishedAfter = finishedBefore + delta;
                var issueQty = ComponentIssueForProgress(line.QuantityPerUnit, finishedBefore, finishedAfter);
                if (issueQty <= 0)
                    continue;

                var component = await _productRepository.GetByIdAsync(line.ComponentProductId);
                if (component == null)
                    throw new NotFoundException($"Bileşen bulunamadı: {line.ComponentProductName}");

                var issueMovement = new StockMovement
                {
                    ProductId = component.Id,
                    WarehouseId = warehouseId,
                    Type = StockMovementType.Issue,
                    Category = StockMovementCategory.Production,
                    Quantity = issueQty,
                    UnitPrice = component.Price,
                    TaxAmount = 0,
                    LineTotal = issueQty * component.Price,
                    Description = $"Üretim emri {order.OrderNumber} — bileşen tüketimi ({delta} adet)"
                };
                await _lotStockService.ApplyIssueAsync(component, issueMovement);
                await _movementRepository.AddAsync(issueMovement);
                componentCostTotal += issueMovement.CostTotal;
            }

            var entryLot = finishedProduct.TrackLots
                ? $"{order.OrderNumber}-{DateTime.UtcNow:yyyyMMddHHmmss}"
                : null;
            var entryMovement = new StockMovement
            {
                ProductId = finishedProduct.Id,
                WarehouseId = warehouseId,
                Type = StockMovementType.Entry,
                Category = StockMovementCategory.Production,
                Quantity = delta,
                UnitPrice = finishedProduct.Price,
                // Mamül maliyeti tüketilen bileşenlerin maliyetinden gelir.
                UnitCost = delta > 0 ? Math.Round(componentCostTotal / delta, 4) : 0,
                TaxAmount = 0,
                LineTotal = delta * finishedProduct.Price,
                Description = $"Üretim emri {order.OrderNumber} — mamül girişi ({delta} adet)"
            };
            await _lotStockService.ApplyEntryAsync(finishedProduct, entryMovement, entryLot);
            await _movementRepository.AddAsync(entryMovement);

            ApplyOperationProgress(target, delta, order.Quantity);

            if (target.CompletedQuantity >= order.Quantity)
            {
                order.Status = ProductionOrderStatus.Completed;
                order.CompletedAt = DateTime.UtcNow;
            }
            else
            {
                order.Status = ProductionOrderStatus.InProgress;
            }

            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        var refreshed = await _orderRepository.GetByIdAsync(order.Id);
        return MapToDto(refreshed ?? order);
    }

    public async Task<ProductionOrderDto> CancelAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        if (order == null)
            throw new NotFoundException("Üretim emri bulunamadı.");

        if (order.Status is ProductionOrderStatus.Completed or ProductionOrderStatus.Cancelled)
            throw new BusinessRuleException("Tamamlanmış veya iptal edilmiş üretim emri iptal edilemez.");

        order.Status = ProductionOrderStatus.Cancelled;
        await _auditService.LogAsync(
            AuditActions.Cancelled,
            AuditEntityTypes.ProductionOrder,
            order.Id,
            order.OrderNumber,
            "Üretim emri iptal edildi.");
        await _unitOfWork.SaveChangesAsync();
        return MapToDto(order);
    }

    public async Task DeleteAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id);
        if (order == null)
            throw new NotFoundException("Üretim emri bulunamadı.");

        if (order.Status != ProductionOrderStatus.Draft)
            throw new BusinessRuleException("Yalnızca taslak üretim emri silinebilir.");

        _orderRepository.Remove(order);
        await _auditService.LogAsync(
            AuditActions.Deleted,
            AuditEntityTypes.ProductionOrder,
            order.Id,
            order.OrderNumber,
            "Taslak üretim emri silindi.");
        await _unitOfWork.SaveChangesAsync();
    }

    private static int GetMaxAllowed(IReadOnlyList<ProductionOrderOperation> ops, int index, int orderQty)
    {
        if (index == 0)
            return orderQty;
        return Math.Min(orderQty, ops[index - 1].CompletedQuantity);
    }

    /// <summary>
    /// Kesirli reçetelerde parçalı bildirimin toplam sarfiyatı, kümülatif Ceiling farkına göre hesaplanır.
    /// </summary>
    private static int ComponentIssueForProgress(decimal quantityPerUnit, int finishedBefore, int finishedAfter)
    {
        if (finishedAfter <= finishedBefore)
            return 0;

        var before = (int)Math.Ceiling(quantityPerUnit * finishedBefore);
        var after = (int)Math.Ceiling(quantityPerUnit * finishedAfter);
        return Math.Max(0, after - before);
    }

    private static void ApplyOperationProgress(ProductionOrderOperation op, int delta, int orderQty)
    {
        op.CompletedQuantity += delta;
        if (op.CompletedQuantity >= orderQty)
        {
            op.Status = ProductionOrderOperationStatus.Completed;
            op.CompletedAt = DateTime.UtcNow;
        }
        else
        {
            op.Status = ProductionOrderOperationStatus.InProgress;
            op.CompletedAt = null;
        }
    }

    private static ProductionOrderDto MapToDto(ProductionOrder o)
    {
        var ops = o.Operations.OrderBy(op => op.Sequence).ToList();
        var opDtos = new List<ProductionOrderOperationDto>();
        for (var i = 0; i < ops.Count; i++)
        {
            var op = ops[i];
            var maxAllowed = GetMaxAllowed(ops, i, o.Quantity);
            var maxCompletable = Math.Max(0, maxAllowed - op.CompletedQuantity);
            opDtos.Add(new ProductionOrderOperationDto
            {
                Id = op.Id,
                OperationId = op.OperationId,
                OperationName = op.OperationName,
                Sequence = op.Sequence,
                DurationMinutes = op.DurationMinutes,
                CompletedQuantity = op.CompletedQuantity,
                MaxCompletableQuantity = maxCompletable,
                Status = op.Status,
                CompletedAt = op.CompletedAt
            });
        }

        var next = opDtos.FirstOrDefault(op => op.MaxCompletableQuantity > 0);

        return new ProductionOrderDto
        {
            Id = o.Id,
            OrderNumber = o.OrderNumber,
            ProductId = o.ProductId,
            ProductName = o.Product?.Name ?? "Bilinmiyor",
            ProductSku = o.Product?.Sku ?? "",
            Quantity = o.Quantity,
            Status = o.Status,
            SalesOrderId = o.SalesOrderId,
            SalesOrderNumber = o.SalesOrder?.OrderNumber,
            Description = o.Description,
            EstimatedDurationMinutes = o.EstimatedDurationMinutes,
            CreatedAt = o.CreatedAt,
            CompletedAt = o.CompletedAt,
            NextOperationId = next?.Id,
            CompletedOperationCount = ops.Count(op => op.Status == ProductionOrderOperationStatus.Completed),
            Lines = o.Lines.Select(l => new ProductionOrderLineDto
            {
                Id = l.Id,
                ComponentProductId = l.ComponentProductId,
                ComponentProductName = l.ComponentProductName,
                QuantityPerUnit = l.QuantityPerUnit,
                RequiredQuantity = l.RequiredQuantity,
                CurrentStock = l.ComponentProduct?.CurrentStock
            }).ToList(),
            Operations = opDtos
        };
    }
}
