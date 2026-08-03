using MiniERP.Application.DTOs.WorkCenter;

namespace MiniERP.Application.Services.Interfaces;

public interface IWorkCenterService
{
    Task<IEnumerable<WorkCenterDto>> GetAllAsync();
    Task<WorkCenterDto?> GetByIdAsync(Guid id);
    Task<WorkCenterDto> CreateAsync(CreateWorkCenterDto dto);
    Task UpdateAsync(Guid id, UpdateWorkCenterDto dto);
    Task DeleteAsync(Guid id);
}
