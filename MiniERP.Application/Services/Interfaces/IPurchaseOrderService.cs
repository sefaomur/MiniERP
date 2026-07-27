using MiniERP.Application.DTOs.PurchaseOrder;

namespace MiniERP.Application.Services.Interfaces;

public interface IPurchaseOrderService
{
    Task<IReadOnlyList<PurchaseOrderDto>> GetAllAsync();
    Task<PurchaseOrderDto?> GetByIdAsync(Guid id);
    Task<PurchaseOrderDto> CreateAsync(CreatePurchaseOrderDto dto);
    Task<PurchaseOrderDto> UpdateAsync(Guid id, UpdatePurchaseOrderDto dto);
    Task DeleteAsync(Guid id);
    Task<PurchaseOrderDto> ConfirmAsync(Guid id);
    Task<PurchaseOrderDto> CancelAsync(Guid id);
    Task<PurchaseOrderDto> ReceiveAsync(Guid id, ReceivePurchaseOrderDto dto);
}
