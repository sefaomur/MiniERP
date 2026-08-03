using MiniERP.Application.DTOs.ProductionOrder;

namespace MiniERP.Application.Services.Interfaces;

public interface IProductionOrderService
{
    Task<IEnumerable<ProductionOrderDto>> GetAllAsync();
    Task<ProductionOrderDto?> GetByIdAsync(Guid id);
    Task<ProductionOrderDto> CreateAsync(CreateProductionOrderDto dto);
    Task<ProductionOrderDto> ReleaseAsync(Guid id);
    Task<ProductionOrderDto> CompleteOperationAsync(Guid orderId, Guid operationId, CompleteProductionOperationDto dto);
    Task<ProductionOrderDto> ScrapOperationAsync(Guid orderId, Guid operationId, ScrapProductionOperationDto dto);
    Task<ProductionOrderDto> ReworkOperationAsync(Guid orderId, Guid operationId, ReworkProductionOperationDto dto);
    Task<ProductionOrderDto> ReverseConfirmationAsync(Guid orderId, Guid confirmationId);
    Task<ProductionOrderDto> ShortCloseAsync(Guid id, string? scrapReason = null);
    Task<ProductionOrderDto> SplitAsync(Guid id, SplitProductionOrderDto dto);
    Task<ProductionOrderDto> CancelAsync(Guid id);
    Task DeleteAsync(Guid id);
    Task<IReadOnlyList<ShopFloorQueueItemDto>> GetShopFloorQueueAsync(Guid? workCenterId = null);
    Task<IReadOnlyList<WorkCenterLoadDto>> GetWorkCenterLoadAsync();
}
