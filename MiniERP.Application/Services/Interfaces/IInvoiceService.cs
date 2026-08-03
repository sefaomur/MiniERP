using MiniERP.Application.DTOs.Invoice;

namespace MiniERP.Application.Services.Interfaces;

public interface IInvoiceService
{
    Task<IEnumerable<InvoiceDto>> GetAllAsync();
    Task<InvoiceDto?> GetByIdAsync(Guid id);
    Task<InvoiceDto> ApproveWarehouseAsync(Guid id, ApproveWarehouseDto? dto = null);
    Task<InvoiceDto> RejectWarehouseAsync(Guid id, RejectWarehouseDto dto);
    Task<InvoiceDto> CreateInvoiceFromWaybillAsync(Guid waybillId, CreateInvoiceFromWaybillDto? dto = null);
    Task<ThreeWayMatchResultDto> PreviewMatchAsync(Guid waybillId, CreateInvoiceFromWaybillDto? dto = null);
    Task<InvoiceDto> CancelAsync(Guid id, CancelInvoiceDto dto);
    Task DeleteAsync(Guid id);
}
