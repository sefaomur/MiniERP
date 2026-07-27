using MiniERP.Application.DTOs.Invoice;

namespace MiniERP.Application.Services.Interfaces;

public interface IInvoiceService
{
    Task<IEnumerable<InvoiceDto>> GetAllAsync();
    Task<InvoiceDto?> GetByIdAsync(Guid id);
    Task UpdateStatusAsync(Guid id, UpdateInvoiceStatusDto dto);
    Task<InvoiceDto> ApproveWarehouseAsync(Guid id, ApproveWarehouseDto? dto = null);
    Task<InvoiceDto> CreateInvoiceFromWaybillAsync(Guid waybillId);
    Task DeleteAsync(Guid id);
}
