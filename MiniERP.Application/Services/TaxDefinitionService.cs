using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.TaxDefinition;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Application.Services;

public class TaxDefinitionService : ITaxDefinitionService
{
    private readonly ITaxDefinitionRepository _repository;
    public TaxDefinitionService(ITaxDefinitionRepository repository) { _repository = repository; }

    public async Task<IEnumerable<TaxDefinitionDto>> GetAllAsync() =>
        (await _repository.GetAllAsync()).Select(Map);

    public async Task<TaxDefinitionDto?> GetByIdAsync(Guid id)
    {
        var entity = await _repository.GetByIdAsync(id);
        return entity == null ? null : Map(entity);
    }

    public async Task<TaxDefinitionDto> CreateAsync(CreateTaxDefinitionDto dto)
    {
        var code = dto.Code.Trim().ToUpperInvariant();
        if (await _repository.CodeExistsAsync(code))
            throw new ConflictException("Bu vergi kodu zaten kullanılıyor.");

        var entity = new TaxDefinition
        {
            Name = dto.Name.Trim(),
            Code = code,
            CalculationType = dto.CalculationType,
            DefaultValue = dto.DefaultValue,
            Applicability = dto.Applicability,
            IsDefault = dto.IsDefault,
            IsActive = dto.IsActive
        };
        await _repository.AddAsync(entity);
        await _repository.SaveChangesAsync();
        return Map(entity);
    }

    public async Task UpdateAsync(Guid id, UpdateTaxDefinitionDto dto)
    {
        var entity = await _repository.GetByIdAsync(id)
            ?? throw new NotFoundException("Vergi tanımı bulunamadı.");
        var code = dto.Code.Trim().ToUpperInvariant();
        if (await _repository.CodeExistsAsync(code, id))
            throw new ConflictException("Bu vergi kodu zaten kullanılıyor.");

        entity.Name = dto.Name.Trim();
        entity.Code = code;
        entity.CalculationType = dto.CalculationType;
        entity.DefaultValue = dto.DefaultValue;
        entity.Applicability = dto.Applicability;
        entity.IsDefault = dto.IsDefault;
        entity.IsActive = dto.IsActive;
        _repository.Update(entity);
        await _repository.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid id)
    {
        var entity = await _repository.GetByIdAsync(id)
            ?? throw new NotFoundException("Vergi tanımı bulunamadı.");
        // Geçmiş finansal kayıtlar tanıma bağlı olduğundan fiziksel silmek yerine pasifleştir.
        entity.IsActive = false;
        _repository.Update(entity);
        await _repository.SaveChangesAsync();
    }

    private static TaxDefinitionDto Map(TaxDefinition t) => new()
    {
        Id = t.Id,
        Name = t.Name,
        Code = t.Code,
        CalculationType = t.CalculationType,
        DefaultValue = t.DefaultValue,
        Applicability = t.Applicability,
        IsDefault = t.IsDefault,
        IsActive = t.IsActive
    };
}
