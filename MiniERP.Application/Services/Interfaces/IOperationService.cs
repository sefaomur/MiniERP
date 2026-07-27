using MiniERP.Application.DTOs.Operation;

namespace MiniERP.Application.Services.Interfaces;

public interface IOperationService
{
    Task<IEnumerable<OperationDto>> GetAllAsync();
    Task<OperationDto?> GetByIdAsync(Guid id);
    Task<OperationDto> CreateAsync(CreateOperationDto dto);
    Task UpdateAsync(Guid id, UpdateOperationDto dto);
    Task DeleteAsync(Guid id);
}
