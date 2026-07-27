using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Operation;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Application.Services;

public class OperationService : IOperationService
{
    private readonly IOperationRepository _repository;

    public OperationService(IOperationRepository repository)
    {
        _repository = repository;
    }

    public async Task<IEnumerable<OperationDto>> GetAllAsync()
    {
        var operations = await _repository.GetAllAsync();
        return operations.Select(Map);
    }

    public async Task<OperationDto?> GetByIdAsync(Guid id)
    {
        var op = await _repository.GetByIdAsync(id);
        return op == null ? null : Map(op);
    }

    public async Task<OperationDto> CreateAsync(CreateOperationDto dto)
    {
        var operation = new Operation { Name = dto.Name, IsActive = dto.IsActive };
        await _repository.AddAsync(operation);
        await _repository.SaveChangesAsync();
        return await GetByIdAsync(operation.Id)
            ?? throw new NotFoundException("Operasyon oluşturulamadı.");
    }

    public async Task UpdateAsync(Guid id, UpdateOperationDto dto)
    {
        var operation = await _repository.GetByIdAsync(id);
        if (operation == null) throw new NotFoundException("Operasyon bulunamadı.");

        operation.Name = dto.Name;
        operation.IsActive = dto.IsActive;

        _repository.Update(operation);
        await _repository.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var operation = await _repository.GetByIdAsync(id);
        if (operation == null) throw new NotFoundException("Operasyon bulunamadı.");

        _repository.Delete(operation);
        await _repository.SaveChangesAsync();
    }

    private static OperationDto Map(Operation o) => new()
    {
        Id = o.Id,
        Name = o.Name,
        IsActive = o.IsActive
    };
}
