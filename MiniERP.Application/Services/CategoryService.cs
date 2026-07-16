using MiniERP.Application.Common.Exceptions;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.DTOs.Category;
using MiniERP.Application.Services.Interfaces;
using MiniERP.Domain.Entities;

namespace MiniERP.Application.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;

    public CategoryService(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<IEnumerable<CategoryDto>> GetAllCategoriesAsync()
    {
        var categories = await _categoryRepository.GetAllAsync();
        return categories.Select(c => new CategoryDto 
        { 
            Id = c.Id, Name = c.Name, Description = c.Description, IsActive = c.IsActive 
        });
    }

    public async Task<CategoryDto?> GetCategoryByIdAsync(Guid id)
    {
        var c = await _categoryRepository.GetByIdAsync(id);
        if (c == null) return null;
        return new CategoryDto { Id = c.Id, Name = c.Name, Description = c.Description, IsActive = c.IsActive };
    }

    public async Task<CategoryDto> CreateCategoryAsync(CreateCategoryDto dto)
    {
        var category = new Category { Name = dto.Name, Description = dto.Description, IsActive = dto.IsActive };
        await _categoryRepository.AddAsync(category);
        await _categoryRepository.SaveChangesAsync();
        return await GetCategoryByIdAsync(category.Id) ?? throw new NotFoundException("Kategori oluşturulamadı.");
    }

    public async Task UpdateCategoryAsync(Guid id, UpdateCategoryDto dto)
    {
        var category = await _categoryRepository.GetByIdAsync(id);
        if (category == null) throw new NotFoundException("Kategori bulunamadı.");
        
        category.Name = dto.Name;
        category.Description = dto.Description;
        category.IsActive = dto.IsActive;
        
        _categoryRepository.Update(category);
        await _categoryRepository.SaveChangesAsync();
    }

    public async Task DeleteCategoryAsync(Guid id)
    {
        var category = await _categoryRepository.GetByIdAsync(id);
        if (category == null) throw new NotFoundException("Kategori bulunamadı.");
        
        _categoryRepository.Delete(category);
        await _categoryRepository.SaveChangesAsync();
    }
}