using MiniERP.Application.DTOs.Invoice;
namespace MiniERP.Application.Services.Interfaces;

public interface IInvoiceService
{
    Task<IEnumerable<InvoiceDto>> GetAllAsync();
    Task<InvoiceDto?> GetByIdAsync(Guid id);
    Task<InvoiceDto> CreateAsync(CreateInvoiceDto dto);
    Task UpdateStatusAsync(Guid id, UpdateInvoiceStatusDto dto);
    Task DeleteAsync(Guid id);
}
