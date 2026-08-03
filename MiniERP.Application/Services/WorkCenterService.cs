using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.WorkCenter;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Application.Services;

public class WorkCenterService : IWorkCenterService
{
    private readonly IWorkCenterRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public WorkCenterService(IWorkCenterRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<IEnumerable<WorkCenterDto>> GetAllAsync() =>
        (await _repository.GetAllAsync()).Select(Map);

    public async Task<WorkCenterDto?> GetByIdAsync(Guid id)
    {
        var entity = await _repository.GetByIdAsync(id);
        return entity == null ? null : Map(entity);
    }

    public async Task<WorkCenterDto> CreateAsync(CreateWorkCenterDto dto)
    {
        var code = dto.Code.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(code))
            throw new BusinessRuleException("İş merkezi kodu zorunludur.");
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new BusinessRuleException("İş merkezi adı zorunludur.");
        if (await _repository.GetByCodeAsync(code) != null)
            throw new BusinessRuleException($"İş merkezi kodu zaten var: {code}");

        var entity = new WorkCenter
        {
            Code = code,
            Name = dto.Name.Trim(),
            CapacityPerHour = dto.CapacityPerHour,
            IsActive = true
        };
        await _repository.AddAsync(entity);
        await _unitOfWork.SaveChangesAsync();
        return Map(entity);
    }

    public async Task UpdateAsync(Guid id, UpdateWorkCenterDto dto)
    {
        var entity = await _repository.GetByIdAsync(id)
            ?? throw new NotFoundException("İş merkezi bulunamadı.");

        var code = dto.Code.Trim().ToUpperInvariant();
        var existing = await _repository.GetByCodeAsync(code);
        if (existing != null && existing.Id != id)
            throw new BusinessRuleException($"İş merkezi kodu zaten var: {code}");

        entity.Code = code;
        entity.Name = dto.Name.Trim();
        entity.IsActive = dto.IsActive;
        entity.CapacityPerHour = dto.CapacityPerHour;
        _repository.Update(entity);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var entity = await _repository.GetByIdAsync(id)
            ?? throw new NotFoundException("İş merkezi bulunamadı.");
        _repository.Delete(entity);
        await _unitOfWork.SaveChangesAsync();
    }

    private static WorkCenterDto Map(WorkCenter w) => new()
    {
        Id = w.Id,
        Code = w.Code,
        Name = w.Name,
        IsActive = w.IsActive,
        CapacityPerHour = w.CapacityPerHour
    };
}
