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
    private readonly IWorkCenterRepository _workCenterRepository;
    private readonly ICurrentUserService _currentUser;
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
        IWorkCenterRepository workCenterRepository,
        ICurrentUserService currentUser,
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
        _workCenterRepository = workCenterRepository;
        _currentUser = currentUser;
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
        var product = await _productRepository.GetByIdAsync(dto.ProductId)
            ?? throw new NotFoundException("Ürün bulunamadı.");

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

        var warehouseId = await _warehouseService.ResolveWarehouseIdAsync(dto.WarehouseId);
        await _warehouseService.EnsureWipWarehouseAsync();
        var orderedOps = bom.Operations.OrderBy(o => o.Sequence).ToList();
        var lastOpId = orderedOps[^1].OperationId;

        var order = new ProductionOrder
        {
            OrderNumber = await _documentNumbers.NextAsync(DocumentTypes.ProductionOrder),
            ProductId = product.Id,
            WarehouseId = warehouseId,
            Quantity = dto.Quantity,
            Status = ProductionOrderStatus.Draft,
            SalesOrderId = dto.SalesOrderId,
            Description = dto.Description,
            PlannedStart = dto.PlannedStart,
            PlannedEnd = dto.PlannedEnd,
            EstimatedDurationMinutes = orderedOps.Sum(o => o.DurationMinutes) * dto.Quantity,
            Lines = bom.Lines.Select(l =>
            {
                var required = (int)Math.Ceiling(l.Quantity * dto.Quantity);
                if (required < 1) required = 1;
                return new ProductionOrderLine
                {
                    ComponentProductId = l.ComponentProductId,
                    ComponentProductName = l.ComponentProduct?.Name ?? "Bilinmiyor",
                    QuantityPerUnit = l.Quantity,
                    RequiredQuantity = required,
                    BackflushOperationId = l.BackflushOperationId ?? lastOpId
                };
            }).ToList(),
            Operations = orderedOps.Select(o => new ProductionOrderOperation
            {
                OperationId = o.OperationId,
                OperationName = o.Operation?.Name ?? "Operasyon",
                WorkCenterId = o.WorkCenterId,
                WorkCenterCode = o.WorkCenter?.Code,
                WorkCenterName = o.WorkCenter?.Name,
                Sequence = o.Sequence,
                DurationMinutes = o.DurationMinutes,
                CompletedQuantity = 0,
                ScrappedQuantity = 0,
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
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Üretim emri bulunamadı.");

        if (order.Status != ProductionOrderStatus.Draft)
            throw new BusinessRuleException("Yalnızca taslak üretim emri serbest bırakılabilir.");

        if (order.Operations.Count == 0)
            throw new BusinessRuleException("Üretim emrinde operasyon adımı yok.");

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            foreach (var line in order.Lines)
            {
                var component = await _productRepository.GetByIdAsync(line.ComponentProductId)
                    ?? throw new NotFoundException($"Bileşen bulunamadı: {line.ComponentProductName}");
                var toReserve = line.RequiredQuantity - line.ReservedQuantity;
                if (toReserve > 0)
                {
                    await _lotStockService.ReserveAsync(component, order.WarehouseId, toReserve);
                    line.ReservedQuantity += toReserve;
                }
            }

            order.Status = ProductionOrderStatus.Released;
            await _auditService.LogAsync(
                AuditActions.Released,
                AuditEntityTypes.ProductionOrder,
                order.Id,
                order.OrderNumber,
                "Üretim emri serbest bırakıldı; bileşenler rezerve edildi.");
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

    public async Task<ProductionOrderDto> CompleteOperationAsync(
        Guid orderId,
        Guid operationId,
        CompleteProductionOperationDto dto)
    {
        var goodQty = Math.Max(0, dto.Quantity);
        var scrapQty = Math.Max(0, dto.ScrapQuantity);
        var reworkQty = Math.Max(0, dto.ReworkQuantity);
        if (goodQty <= 0 && scrapQty <= 0 && reworkQty <= 0)
            throw new BusinessRuleException(
                "İyi ürün, fire veya yeniden iş miktarından en az biri 0'dan büyük olmalıdır.");

        var order = await _orderRepository.GetByIdAsync(orderId)
            ?? throw new NotFoundException("Üretim emri bulunamadı.");

        if (order.Status is not (ProductionOrderStatus.Released or ProductionOrderStatus.InProgress))
            throw new BusinessRuleException("Yalnızca serbest veya devam eden üretim emrinde adım bildirilebilir.");

        var ops = order.Operations.OrderBy(o => o.Sequence).ToList();
        var targetIndex = ops.FindIndex(o => o.Id == operationId);
        if (targetIndex < 0)
            throw new NotFoundException("Operasyon adımı bulunamadı.");

        if (reworkQty > 0 && targetIndex == 0)
            throw new BusinessRuleException(
                "İlk operasyonda yeniden iş yapılamaz; geri gönderilecek önceki adım yok.");

        var target = ops[targetIndex];
        var maxGood = GetMaxCompletable(ops, targetIndex, order.Quantity);
        var maxScrap = GetMaxScrapable(ops, targetIndex, order.Quantity);
        var maxRework = GetMaxReworkable(ops, targetIndex, order.Quantity);

        if (goodQty > maxGood)
            throw new BusinessRuleException($"En fazla {maxGood} adet iyi ürün bildirilebilir.");
        if (scrapQty > maxScrap)
            throw new BusinessRuleException($"En fazla {maxScrap} adet fire bildirilebilir.");
        if (reworkQty > maxRework)
            throw new BusinessRuleException($"En fazla {maxRework} adet yeniden iş bildirilebilir.");
        if (goodQty + scrapQty + reworkQty > maxScrap)
            throw new BusinessRuleException($"İyi + fire + yeniden iş toplamı WIP'i ({maxScrap}) aşamaz.");

        if (scrapQty > 0 && string.IsNullOrWhiteSpace(dto.ScrapReason))
            throw new BusinessRuleException("Fire bildirirken gerekçe zorunludur.");
        if (reworkQty > 0 && string.IsNullOrWhiteSpace(dto.ReworkReason))
            throw new BusinessRuleException("Yeniden iş bildirirken gerekçe zorunludur.");

        var isLast = targetIndex == ops.Count - 1;
        var confirmation = new ProductionOrderConfirmation
        {
            ProductionOrderId = order.Id,
            ProductionOrderOperationId = target.Id,
            Quantity = goodQty,
            ScrapQuantity = scrapQty,
            ScrapReason = string.IsNullOrWhiteSpace(dto.ScrapReason) ? null : dto.ScrapReason.Trim(),
            ReworkQuantity = reworkQty,
            ReworkReason = string.IsNullOrWhiteSpace(dto.ReworkReason) ? null : dto.ReworkReason.Trim(),
            UserId = _currentUser.UserId
        };

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            // Backflush yalnızca iyi + fire için; yeniden iş stok hareketi üretmez.
            var progressDelta = goodQty + scrapQty;
            if (progressDelta > 0)
            {
                var finishedBefore = target.CompletedQuantity + target.ScrappedQuantity;
                var finishedAfter = finishedBefore + progressDelta;
                await ApplyBackflushAsync(order, target.OperationId, isLast, finishedBefore, finishedAfter, confirmation);
            }

            if (isLast && goodQty > 0)
            {
                await ApplyFinishedGoodsEntryAsync(
                    order,
                    goodQty,
                    confirmation,
                    dto.FinishedLotNumber,
                    dto.FinishedLotExpiryDate);
                order.ProducedQuantity += goodQty;
            }

            if (target.StartedAt == null)
                target.StartedAt = DateTime.UtcNow;

            target.CompletedQuantity += goodQty;
            target.ScrappedQuantity += scrapQty;
            order.ScrappedQuantity += scrapQty;

            if (reworkQty > 0)
            {
                var previous = ops[targetIndex - 1];
                if (previous.CompletedQuantity < reworkQty)
                    throw new BusinessRuleException(
                        "Önceki operasyonun tamamlanan miktarı yeniden iş için yetersiz.");
                previous.CompletedQuantity -= reworkQty;
                target.ReworkedQuantity += reworkQty;
                order.ReworkedQuantity += reworkQty;
            }

            FinalizeOperationStatuses(ops, order.Quantity);

            await _orderRepository.AddConfirmationAsync(confirmation);
            order.Status = IsOrderFullyDone(order, ops)
                ? ProductionOrderStatus.Completed
                : ProductionOrderStatus.InProgress;
            if (order.Status == ProductionOrderStatus.Completed)
            {
                order.CompletedAt = DateTime.UtcNow;
                await ReleaseUnusedReservationsAsync(order);
            }

            await _auditService.LogAsync(
                AuditActions.Confirmed,
                AuditEntityTypes.ProductionOrder,
                order.Id,
                order.OrderNumber,
                $"{target.OperationName}: +{goodQty} iyi, +{scrapQty} fire, +{reworkQty} yeniden iş");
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

    public Task<ProductionOrderDto> ScrapOperationAsync(
        Guid orderId,
        Guid operationId,
        ScrapProductionOperationDto dto) =>
        CompleteOperationAsync(orderId, operationId, new CompleteProductionOperationDto
        {
            Quantity = 0,
            ScrapQuantity = dto.ScrapQuantity,
            ScrapReason = dto.ScrapReason
        });

    public Task<ProductionOrderDto> ReworkOperationAsync(
        Guid orderId,
        Guid operationId,
        ReworkProductionOperationDto dto) =>
        CompleteOperationAsync(orderId, operationId, new CompleteProductionOperationDto
        {
            Quantity = 0,
            ScrapQuantity = 0,
            ReworkQuantity = dto.ReworkQuantity,
            ReworkReason = dto.ReworkReason
        });

    public async Task<ProductionOrderDto> ReverseConfirmationAsync(Guid orderId, Guid confirmationId)
    {
        var order = await _orderRepository.GetByIdAsync(orderId)
            ?? throw new NotFoundException("Üretim emri bulunamadı.");

        if (order.Status is ProductionOrderStatus.Cancelled)
            throw new BusinessRuleException("İptal edilmiş emirde teyit geri alınamaz.");

        var confirmation = order.Confirmations
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefault(c => c.Id == confirmationId)
            ?? throw new NotFoundException("Teyit bulunamadı.");

        if (confirmation.IsReversed)
            throw new BusinessRuleException("Teyit zaten geri alınmış.");

        var latestActive = order.Confirmations
            .Where(c => !c.IsReversed)
            .OrderByDescending(c => c.CreatedAt)
            .FirstOrDefault();
        if (latestActive == null || latestActive.Id != confirmation.Id)
            throw new BusinessRuleException("Yalnızca en son aktif teyit geri alınabilir.");

        var target = order.Operations.FirstOrDefault(o => o.Id == confirmation.ProductionOrderOperationId)
            ?? throw new NotFoundException("Operasyon adımı bulunamadı.");

        var ops = order.Operations.OrderBy(o => o.Sequence).ToList();
        var isLast = ops.Count > 0 && ops[^1].Id == target.Id;

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            var movements = confirmation.StockMovements.ToList();
            foreach (var movement in movements.OrderByDescending(m => m.CreatedAt))
            {
                var product = await _productRepository.GetByIdAsync(movement.ProductId)
                    ?? throw new NotFoundException("Ürün bulunamadı.");
                await _lotStockService.ReverseAsync(product, movement);
                _movementRepository.Delete(movement);

                if (movement.Type == StockMovementType.Issue && movement.Category == StockMovementCategory.Production)
                {
                    var line = order.Lines.FirstOrDefault(l => l.ComponentProductId == movement.ProductId);
                    if (line != null)
                    {
                        line.IssuedQuantity = Math.Max(0, line.IssuedQuantity - movement.Quantity);
                        // Rezervasyonu geri koy
                        await _lotStockService.ReserveAsync(product, order.WarehouseId, movement.Quantity);
                        line.ReservedQuantity += movement.Quantity;
                    }
                }
            }

            if (isLast && confirmation.Quantity > 0)
                order.ProducedQuantity = Math.Max(0, order.ProducedQuantity - confirmation.Quantity);

            target.CompletedQuantity = Math.Max(0, target.CompletedQuantity - confirmation.Quantity);
            target.ScrappedQuantity = Math.Max(0, target.ScrappedQuantity - confirmation.ScrapQuantity);
            order.ScrappedQuantity = Math.Max(0, order.ScrappedQuantity - confirmation.ScrapQuantity);

            if (confirmation.ReworkQuantity > 0)
            {
                var targetIndex = ops.FindIndex(o => o.Id == target.Id);
                if (targetIndex > 0)
                {
                    var previous = ops[targetIndex - 1];
                    previous.CompletedQuantity += confirmation.ReworkQuantity;
                }

                target.ReworkedQuantity = Math.Max(0, target.ReworkedQuantity - confirmation.ReworkQuantity);
                order.ReworkedQuantity = Math.Max(0, order.ReworkedQuantity - confirmation.ReworkQuantity);
            }

            FinalizeOperationStatuses(ops, order.Quantity);

            confirmation.IsReversed = true;
            order.Status = IsOrderFullyDone(order, ops)
                ? ProductionOrderStatus.Completed
                : (ops.Any(o => o.CompletedQuantity > 0 || o.ScrappedQuantity > 0 || o.ReworkedQuantity > 0)
                    ? ProductionOrderStatus.InProgress
                    : ProductionOrderStatus.Released);
            if (order.Status != ProductionOrderStatus.Completed)
                order.CompletedAt = null;

            await _auditService.LogAsync(
                AuditActions.Reversed,
                AuditEntityTypes.ProductionOrder,
                order.Id,
                order.OrderNumber,
                $"Teyit geri alındı: {target.OperationName}");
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

    public async Task<ProductionOrderDto> ShortCloseAsync(Guid id, string? scrapReason = null)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Üretim emri bulunamadı.");

        if (order.Status is not (ProductionOrderStatus.Released or ProductionOrderStatus.InProgress))
            throw new BusinessRuleException("Yalnızca serbest / devam eden emir kısa kapatılabilir.");

        var ops = order.Operations.OrderBy(o => o.Sequence).ToList();
        if (ops.Count == 0)
            throw new BusinessRuleException("Operasyon yok.");

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            // Her adımda WIP'te kalanı fire yaz
            for (var i = 0; i < ops.Count; i++)
            {
                var op = ops[i];
                var remaining = GetMaxScrapable(ops, i, order.Quantity);
                if (remaining <= 0)
                    continue;

                var confirmation = new ProductionOrderConfirmation
                {
                    ProductionOrderId = order.Id,
                    ProductionOrderOperationId = op.Id,
                    Quantity = 0,
                    ScrapQuantity = remaining,
                    ScrapReason = scrapReason ?? "Kısa kapatma",
                    UserId = _currentUser.UserId
                };

                var finishedBefore = op.CompletedQuantity + op.ScrappedQuantity;
                var finishedAfter = finishedBefore + remaining;
                var isLast = i == ops.Count - 1;
                await ApplyBackflushAsync(order, op.OperationId, isLast, finishedBefore, finishedAfter, confirmation);

                if (op.StartedAt == null)
                    op.StartedAt = DateTime.UtcNow;
                op.ScrappedQuantity += remaining;
                order.ScrappedQuantity += remaining;
                await _orderRepository.AddConfirmationAsync(confirmation);
            }

            FinalizeOperationStatuses(ops, order.Quantity);

            order.Status = ProductionOrderStatus.Completed;
            order.CompletedAt = DateTime.UtcNow;
            await ReleaseUnusedReservationsAsync(order);

            await _auditService.LogAsync(
                AuditActions.ShortClosed,
                AuditEntityTypes.ProductionOrder,
                order.Id,
                order.OrderNumber,
                "Üretim emri kısa kapatıldı.");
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

    public async Task<ProductionOrderDto> SplitAsync(Guid id, SplitProductionOrderDto dto)
    {
        if (dto.Quantity <= 0)
            throw new BusinessRuleException("Bölünecek miktar 0'dan büyük olmalıdır.");

        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Üretim emri bulunamadı.");

        if (order.Status is not (ProductionOrderStatus.Released or ProductionOrderStatus.InProgress))
            throw new BusinessRuleException("Yalnızca serbest / devam eden emir bölünebilir.");

        var ops = order.Operations.OrderBy(o => o.Sequence).ToList();
        var firstOp = ops.FirstOrDefault()
            ?? throw new BusinessRuleException("Operasyon yok.");

        // İlk adımda henüz başlamamış kalan miktar bölünebilir
        var remainingUnstarted = order.Quantity - firstOp.CompletedQuantity - firstOp.ScrappedQuantity;
        if (dto.Quantity > remainingUnstarted)
            throw new BusinessRuleException($"En fazla {remainingUnstarted} adet bölünebilir (başlamamış kalan).");

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            // Kaynak emir miktarını düş; rezervasyonları orantılı aktar
            var newOrder = new ProductionOrder
            {
                OrderNumber = await _documentNumbers.NextAsync(DocumentTypes.ProductionOrder),
                ProductId = order.ProductId,
                WarehouseId = order.WarehouseId,
                Quantity = dto.Quantity,
                Status = ProductionOrderStatus.Released,
                SalesOrderId = order.SalesOrderId,
                ParentProductionOrderId = order.Id,
                Description = $"Bölündü: {order.OrderNumber}",
                PlannedStart = order.PlannedStart,
                PlannedEnd = order.PlannedEnd,
                EstimatedDurationMinutes = ops.Sum(o => o.DurationMinutes) * dto.Quantity,
                Operations = ops.Select(o => new ProductionOrderOperation
                {
                    OperationId = o.OperationId,
                    OperationName = o.OperationName,
                    WorkCenterId = o.WorkCenterId,
                    WorkCenterCode = o.WorkCenterCode,
                    WorkCenterName = o.WorkCenterName,
                    Sequence = o.Sequence,
                    DurationMinutes = o.DurationMinutes,
                    Status = ProductionOrderOperationStatus.Pending
                }).ToList(),
                Lines = order.Lines.Select(l =>
                {
                    var required = (int)Math.Ceiling(l.QuantityPerUnit * dto.Quantity);
                    if (required < 1) required = 1;
                    return new ProductionOrderLine
                    {
                        ComponentProductId = l.ComponentProductId,
                        ComponentProductName = l.ComponentProductName,
                        QuantityPerUnit = l.QuantityPerUnit,
                        RequiredQuantity = required,
                        BackflushOperationId = l.BackflushOperationId
                    };
                }).ToList()
            };

            // Rezervasyon aktarımı: yeni emir için reserve, eski satırlardan düş
            foreach (var newLine in newOrder.Lines)
            {
                var oldLine = order.Lines.First(l => l.ComponentProductId == newLine.ComponentProductId);
                var transfer = Math.Min(oldLine.ReservedQuantity, newLine.RequiredQuantity);
                if (transfer > 0)
                {
                    oldLine.ReservedQuantity -= transfer;
                    newLine.ReservedQuantity = transfer;
                }

                var stillNeed = newLine.RequiredQuantity - newLine.ReservedQuantity;
                if (stillNeed > 0)
                {
                    var component = await _productRepository.GetByIdAsync(newLine.ComponentProductId)
                        ?? throw new NotFoundException($"Bileşen bulunamadı: {newLine.ComponentProductName}");
                    await _lotStockService.ReserveAsync(component, order.WarehouseId, stillNeed);
                    newLine.ReservedQuantity += stillNeed;
                }

                // Eski satır RequiredQuantity düş
                var oldRequired = (int)Math.Ceiling(oldLine.QuantityPerUnit * (order.Quantity - dto.Quantity));
                if (oldRequired < 1 && order.Quantity - dto.Quantity > 0) oldRequired = 1;
                if (order.Quantity - dto.Quantity == 0) oldRequired = 0;
                var releaseExtra = oldLine.ReservedQuantity - Math.Min(oldLine.ReservedQuantity, oldRequired);
                if (releaseExtra > 0)
                {
                    var component = await _productRepository.GetByIdAsync(oldLine.ComponentProductId)
                        ?? throw new NotFoundException($"Bileşen bulunamadı: {oldLine.ComponentProductName}");
                    await _lotStockService.ReleaseAsync(component, order.WarehouseId, releaseExtra);
                    oldLine.ReservedQuantity -= releaseExtra;
                }
                oldLine.RequiredQuantity = oldRequired;
            }

            order.Quantity -= dto.Quantity;
            order.EstimatedDurationMinutes = ops.Sum(o => o.DurationMinutes) * order.Quantity;
            FinalizeOperationStatuses(ops, order.Quantity);

            if (IsOrderFullyDone(order, ops))
            {
                order.Status = ProductionOrderStatus.Completed;
                order.CompletedAt = DateTime.UtcNow;
                await ReleaseUnusedReservationsAsync(order);
            }

            await _orderRepository.AddAsync(newOrder);
            await _auditService.LogAsync(
                AuditActions.Split,
                AuditEntityTypes.ProductionOrder,
                order.Id,
                order.OrderNumber,
                $"{dto.Quantity} adet {newOrder.OrderNumber} emrine bölündü.");
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();

            var refreshed = await _orderRepository.GetByIdAsync(newOrder.Id);
            return MapToDto(refreshed ?? newOrder);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }
    }

    public async Task<ProductionOrderDto> CancelAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Üretim emri bulunamadı.");

        if (order.Status is ProductionOrderStatus.Completed or ProductionOrderStatus.Cancelled)
            throw new BusinessRuleException("Tamamlanmış veya iptal edilmiş üretim emri iptal edilemez.");

        if (order.ProducedQuantity > 0 ||
            order.ScrappedQuantity > 0 ||
            order.ReworkedQuantity > 0 ||
            order.Operations.Any(o =>
                o.CompletedQuantity > 0 || o.ScrappedQuantity > 0 || o.ReworkedQuantity > 0) ||
            order.Lines.Any(l => l.IssuedQuantity > 0) ||
            order.Confirmations.Any(c => !c.IsReversed))
            throw new BusinessRuleException(
                "İlerleme, fire veya yeniden iş yapılmış emir iptal edilemez; kısa kapatma veya teyit geri alma kullanın.");

        await _unitOfWork.BeginTransactionAsync();
        try
        {
            await ReleaseUnusedReservationsAsync(order);
            order.Status = ProductionOrderStatus.Cancelled;
            await _auditService.LogAsync(
                AuditActions.Cancelled,
                AuditEntityTypes.ProductionOrder,
                order.Id,
                order.OrderNumber,
                "Üretim emri iptal edildi.");
            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        return MapToDto(order);
    }

    public async Task DeleteAsync(Guid id)
    {
        var order = await _orderRepository.GetByIdAsync(id)
            ?? throw new NotFoundException("Üretim emri bulunamadı.");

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

    public async Task<IReadOnlyList<ShopFloorQueueItemDto>> GetShopFloorQueueAsync(Guid? workCenterId = null)
    {
        var orders = (await _orderRepository.GetAllAsync())
            .Where(o => o.Status is ProductionOrderStatus.Released or ProductionOrderStatus.InProgress);

        var items = new List<ShopFloorQueueItemDto>();
        foreach (var order in orders)
        {
            var ops = order.Operations.OrderBy(o => o.Sequence).ToList();
            for (var i = 0; i < ops.Count; i++)
            {
                var op = ops[i];
                if (workCenterId.HasValue && op.WorkCenterId != workCenterId)
                    continue;

                var maxGood = GetMaxCompletable(ops, i, order.Quantity);
                var maxScrap = GetMaxScrapable(ops, i, order.Quantity);
                var maxRework = GetMaxReworkable(ops, i, order.Quantity);
                if (maxGood <= 0 && maxScrap <= 0)
                    continue;

                items.Add(new ShopFloorQueueItemDto
                {
                    ProductionOrderId = order.Id,
                    OrderNumber = order.OrderNumber,
                    ProductId = order.ProductId,
                    ProductName = order.Product?.Name ?? "Bilinmiyor",
                    ProductSku = order.Product?.Sku ?? "",
                    OperationId = op.OperationId,
                    ProductionOrderOperationId = op.Id,
                    OperationName = op.OperationName,
                    WorkCenterId = op.WorkCenterId,
                    WorkCenterCode = op.WorkCenterCode,
                    WorkCenterName = op.WorkCenterName,
                    Sequence = op.Sequence,
                    DurationMinutes = op.DurationMinutes,
                    OrderQuantity = order.Quantity,
                    CompletedQuantity = op.CompletedQuantity,
                    MaxCompletableQuantity = maxGood,
                    MaxScrapableQuantity = maxScrap,
                    MaxReworkableQuantity = maxRework,
                    InWipQuantity = maxScrap,
                    PlannedStart = order.PlannedStart,
                    PlannedEnd = order.PlannedEnd
                });
            }
        }

        return items
            .OrderBy(i => i.PlannedStart ?? DateTime.MaxValue)
            .ThenBy(i => i.OrderNumber)
            .ThenBy(i => i.Sequence)
            .ToList();
    }

    public async Task<IReadOnlyList<WorkCenterLoadDto>> GetWorkCenterLoadAsync()
    {
        var queue = await GetShopFloorQueueAsync();
        var centers = (await _workCenterRepository.GetAllAsync()).ToDictionary(c => c.Id);

        return queue
            .Where(q => q.WorkCenterId.HasValue)
            .GroupBy(q => q.WorkCenterId!.Value)
            .Select(g =>
            {
                centers.TryGetValue(g.Key, out var center);
                var remainingMinutes = g.Sum(x => x.MaxCompletableQuantity * Math.Max(1, x.DurationMinutes));
                decimal? loadRatio = null;
                if (center?.CapacityPerHour is > 0)
                    loadRatio = Math.Round((decimal)remainingMinutes / 60m / center.CapacityPerHour.Value, 2);

                return new WorkCenterLoadDto
                {
                    WorkCenterId = g.Key,
                    Code = center?.Code ?? g.First().WorkCenterCode ?? "",
                    Name = center?.Name ?? g.First().WorkCenterName ?? "",
                    RemainingMinutes = remainingMinutes,
                    OpenOperationCount = g.Count(),
                    CapacityPerHour = center?.CapacityPerHour,
                    LoadRatio = loadRatio
                };
            })
            .OrderBy(x => x.Code)
            .ToList();
    }

    private async Task ApplyBackflushAsync(
        ProductionOrder order,
        Guid operationId,
        bool isLast,
        int finishedBefore,
        int finishedAfter,
        ProductionOrderConfirmation confirmation)
    {
        var lines = order.Lines
            .Where(l =>
                (l.BackflushOperationId == null && isLast) ||
                l.BackflushOperationId == operationId)
            .ToList();

        foreach (var line in lines)
        {
            var issueQty = ComponentIssueForProgress(line.QuantityPerUnit, finishedBefore, finishedAfter);
            if (issueQty <= 0)
                continue;

            var component = await _productRepository.GetByIdAsync(line.ComponentProductId)
                ?? throw new NotFoundException($"Bileşen bulunamadı: {line.ComponentProductName}");

            var issueMovement = new StockMovement
            {
                ProductId = component.Id,
                WarehouseId = order.WarehouseId,
                Type = StockMovementType.Issue,
                Category = StockMovementCategory.Production,
                Quantity = issueQty,
                UnitPrice = component.Price,
                TaxAmount = 0,
                LineTotal = issueQty * component.Price,
                Description = $"Üretim emri {order.OrderNumber} — bileşen tüketimi",
                ProductionOrderId = order.Id,
                ProductionOrderConfirmationId = confirmation.Id
            };
            await _lotStockService.ApplyIssueAsync(component, issueMovement, null, consumeReservation: true);
            await _movementRepository.AddAsync(issueMovement);
            confirmation.StockMovements.Add(issueMovement);

            var consumeReserve = Math.Min(line.ReservedQuantity, issueQty);
            line.ReservedQuantity -= consumeReserve;
            line.IssuedQuantity += issueQty;
        }
    }

    private async Task ApplyFinishedGoodsEntryAsync(
        ProductionOrder order,
        int goodQty,
        ProductionOrderConfirmation confirmation,
        string? lotNumberOverride,
        DateTime? lotExpiry)
    {
        var finishedProduct = await _productRepository.GetByIdAsync(order.ProductId)
            ?? throw new NotFoundException("Üretilecek ürün bulunamadı.");

        // Bileşen maliyetini bu confirmation'ın issue hareketlerinden topla (oranlı değil; bu teyidin issue'ları)
        var componentCostTotal = confirmation.StockMovements
            .Where(m => m.Type == StockMovementType.Issue)
            .Sum(m => m.CostTotal);

        string? entryLot = null;
        DateTime? entryExpiry = null;
        if (finishedProduct.TrackLots)
        {
            if (!lotExpiry.HasValue)
                throw new BusinessRuleException(
                    $"Lot takibi açık mamül için SKT zorunludur: {finishedProduct.Name}");
            entryLot = string.IsNullOrWhiteSpace(lotNumberOverride)
                ? $"{order.OrderNumber}-{DateTime.UtcNow:yyyyMMddHHmmss}"
                : lotNumberOverride.Trim();
            entryExpiry = lotExpiry;
        }

        var entryMovement = new StockMovement
        {
            ProductId = finishedProduct.Id,
            WarehouseId = order.WarehouseId,
            Type = StockMovementType.Entry,
            Category = StockMovementCategory.Production,
            Quantity = goodQty,
            UnitCost = goodQty > 0 ? Math.Round(componentCostTotal / goodQty, 4) : 0,
            TaxAmount = 0,
            LineTotal = goodQty * finishedProduct.Price,
            Description = $"Üretim emri {order.OrderNumber} — mamül girişi ({goodQty} adet)",
            ProductionOrderId = order.Id,
            ProductionOrderConfirmationId = confirmation.Id
        };

        await _lotStockService.ApplyEntryAsync(finishedProduct, entryMovement, entryLot, entryExpiry);
        await _movementRepository.AddAsync(entryMovement);
        confirmation.StockMovements.Add(entryMovement);
    }

    private async Task ReleaseUnusedReservationsAsync(ProductionOrder order)
    {
        foreach (var line in order.Lines)
        {
            if (line.ReservedQuantity <= 0)
                continue;
            var component = await _productRepository.GetByIdAsync(line.ComponentProductId);
            if (component == null)
                continue;
            await _lotStockService.ReleaseAsync(component, order.WarehouseId, line.ReservedQuantity);
            line.ReservedQuantity = 0;
        }
    }

    /// <summary>Önceki adımın iyi ürünü kadar ilerleyebilir; fire tavanı WIP'tir.</summary>
    private static int GetMaxCompletable(IReadOnlyList<ProductionOrderOperation> ops, int index, int orderQty)
    {
        var available = GetMaxScrapable(ops, index, orderQty);
        return available;
    }

    private static int GetMaxScrapable(IReadOnlyList<ProductionOrderOperation> ops, int index, int orderQty)
    {
        var inflow = index == 0
            ? orderQty
            : ops[index - 1].CompletedQuantity;
        var already = ops[index].CompletedQuantity + ops[index].ScrappedQuantity;
        return Math.Max(0, inflow - already);
    }

    /// <summary>Yeniden iş WIP ile sınırlıdır; ilk operasyonda yapılamaz.</summary>
    private static int GetMaxReworkable(IReadOnlyList<ProductionOrderOperation> ops, int index, int orderQty) =>
        index <= 0 ? 0 : GetMaxScrapable(ops, index, orderQty);

    private static bool IsOrderFullyDone(ProductionOrder order, IReadOnlyList<ProductionOrderOperation> ops)
    {
        if (ops.Count == 0)
            return false;

        // Emir ancak zincirdeki her adımın WIP'i tükendiğinde biter; ara adımlarda
        // bekleyen miktar varsa emir hâlâ devam ediyordur.
        if (ops[0].CompletedQuantity + ops[0].ScrappedQuantity < order.Quantity)
            return false;

        for (var i = 0; i < ops.Count; i++)
        {
            if (GetMaxScrapable(ops, i, order.Quantity) > 0)
                return false;
        }

        return true;
    }

    private static int ComponentIssueForProgress(decimal quantityPerUnit, int finishedBefore, int finishedAfter)
    {
        if (finishedAfter <= finishedBefore)
            return 0;
        var before = (int)Math.Ceiling(quantityPerUnit * finishedBefore);
        var after = (int)Math.Ceiling(quantityPerUnit * finishedAfter);
        return Math.Max(0, after - before);
    }

    private static void ApplyOperationStatus(ProductionOrderOperation op, int orderQty)
    {
        // Status is finalized in MapToDto based on remaining WIP; keep entity roughly accurate.
        var processed = op.CompletedQuantity + op.ScrappedQuantity;
        if (processed <= 0)
        {
            op.Status = ProductionOrderOperationStatus.Pending;
            op.CompletedAt = null;
            return;
        }

        op.Status = ProductionOrderOperationStatus.InProgress;
        op.CompletedAt = null;
    }

    private static void FinalizeOperationStatuses(IReadOnlyList<ProductionOrderOperation> ops, int orderQty)
    {
        for (var i = 0; i < ops.Count; i++)
        {
            var op = ops[i];
            var remaining = GetMaxScrapable(ops, i, orderQty);
            if (remaining <= 0 && (op.CompletedQuantity > 0 || op.ScrappedQuantity > 0))
            {
                op.Status = ProductionOrderOperationStatus.Completed;
                op.CompletedAt ??= DateTime.UtcNow;
            }
            else if (remaining > 0 &&
                     (op.CompletedQuantity > 0 || op.ScrappedQuantity > 0 || op.ReworkedQuantity > 0))
            {
                op.Status = ProductionOrderOperationStatus.InProgress;
                op.CompletedAt = null;
            }
            else
            {
                // WIP yok ve yalnızca rework geçmişi varsa operasyon beklemeye döner.
                op.Status = ProductionOrderOperationStatus.Pending;
                op.CompletedAt = null;
            }
        }
    }

    private static ProductionOrderDto MapToDto(ProductionOrder o)
    {
        var ops = o.Operations.OrderBy(op => op.Sequence).ToList();
        var opDtos = new List<ProductionOrderOperationDto>();
        for (var i = 0; i < ops.Count; i++)
        {
            var op = ops[i];
            var maxGood = GetMaxCompletable(ops, i, o.Quantity);
            var maxScrap = GetMaxScrapable(ops, i, o.Quantity);
            var maxRework = GetMaxReworkable(ops, i, o.Quantity);
            var status = op.Status;
            if (maxGood <= 0 && maxScrap <= 0 && (op.CompletedQuantity > 0 || op.ScrappedQuantity > 0))
            {
                status = ProductionOrderOperationStatus.Completed;
                if (op.CompletedAt == null)
                    op.CompletedAt = DateTime.UtcNow;
            }
            else if (maxScrap > 0 &&
                     (op.CompletedQuantity > 0 || op.ScrappedQuantity > 0 || op.ReworkedQuantity > 0))
            {
                status = ProductionOrderOperationStatus.InProgress;
            }
            else if (op.CompletedQuantity <= 0 && op.ScrappedQuantity <= 0)
            {
                status = ProductionOrderOperationStatus.Pending;
            }

            opDtos.Add(new ProductionOrderOperationDto
            {
                Id = op.Id,
                OperationId = op.OperationId,
                OperationName = op.OperationName,
                WorkCenterId = op.WorkCenterId,
                WorkCenterCode = op.WorkCenterCode,
                WorkCenterName = op.WorkCenterName,
                Sequence = op.Sequence,
                DurationMinutes = op.DurationMinutes,
                CompletedQuantity = op.CompletedQuantity,
                ScrappedQuantity = op.ScrappedQuantity,
                ReworkedQuantity = op.ReworkedQuantity,
                MaxCompletableQuantity = maxGood,
                MaxScrapableQuantity = maxScrap,
                MaxReworkableQuantity = maxRework,
                InWipQuantity = maxScrap,
                Status = status,
                StartedAt = op.StartedAt,
                CompletedAt = op.CompletedAt
            });
        }

        var next = opDtos.FirstOrDefault(op => op.MaxCompletableQuantity > 0 || op.MaxScrapableQuantity > 0);

        return new ProductionOrderDto
        {
            Id = o.Id,
            OrderNumber = o.OrderNumber,
            ProductId = o.ProductId,
            ProductName = o.Product?.Name ?? "Bilinmiyor",
            ProductSku = o.Product?.Sku ?? "",
            ProductTrackLots = o.Product?.TrackLots ?? false,
            WarehouseId = o.WarehouseId,
            WarehouseName = o.Warehouse?.Name,
            Quantity = o.Quantity,
            ProducedQuantity = o.ProducedQuantity,
            ScrappedQuantity = o.ScrappedQuantity,
            ReworkedQuantity = o.ReworkedQuantity,
            Status = o.Status,
            SalesOrderId = o.SalesOrderId,
            SalesOrderNumber = o.SalesOrder?.OrderNumber,
            ParentProductionOrderId = o.ParentProductionOrderId,
            Description = o.Description,
            PlannedStart = o.PlannedStart,
            PlannedEnd = o.PlannedEnd,
            EstimatedDurationMinutes = o.EstimatedDurationMinutes,
            CreatedAt = o.CreatedAt,
            CompletedAt = o.CompletedAt,
            NextOperationId = next?.Id,
            CompletedOperationCount = opDtos.Count(op => op.Status == ProductionOrderOperationStatus.Completed),
            Lines = o.Lines.Select(l => new ProductionOrderLineDto
            {
                Id = l.Id,
                ComponentProductId = l.ComponentProductId,
                ComponentProductName = l.ComponentProductName,
                QuantityPerUnit = l.QuantityPerUnit,
                RequiredQuantity = l.RequiredQuantity,
                ReservedQuantity = l.ReservedQuantity,
                IssuedQuantity = l.IssuedQuantity,
                BackflushOperationId = l.BackflushOperationId,
                CurrentStock = l.ComponentProduct?.CurrentStock
            }).ToList(),
            Operations = opDtos,
            Confirmations = o.Confirmations
                .OrderByDescending(c => c.CreatedAt)
                .Select(c =>
                {
                    var op = ops.FirstOrDefault(x => x.Id == c.ProductionOrderOperationId);
                    return new ProductionOrderConfirmationDto
                    {
                        Id = c.Id,
                        ProductionOrderOperationId = c.ProductionOrderOperationId,
                        OperationName = op?.OperationName ?? "",
                        Sequence = op?.Sequence ?? 0,
                        Quantity = c.Quantity,
                        ScrapQuantity = c.ScrapQuantity,
                        ScrapReason = c.ScrapReason,
                        ReworkQuantity = c.ReworkQuantity,
                        ReworkReason = c.ReworkReason,
                        UserId = c.UserId,
                        IsReversed = c.IsReversed,
                        CreatedAt = c.CreatedAt
                    };
                }).ToList()
        };
    }
}
