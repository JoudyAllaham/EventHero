using EventHero.Application.Categories;
using EventHero.Application.Common;
using EventHero.Domain.Entities;
using EventHero.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EventHero.Infrastructure.Categories;

public class CategoryService : ICategoryService
{
    private readonly EventHeroDbContext _db;

    public CategoryService(EventHeroDbContext db) => _db = db;

    public async Task<IList<CategoryDto>> GetAllAsync(bool includeInactive)
    {
        var query = includeInactive ? _db.Categories : _db.Categories.Where(c => c.IsActive);
        return await query.OrderBy(c => c.CategoryId).Select(c => ToDto(c)).ToListAsync();
    }

    public async Task<ServiceResult<CategoryDto>> CreateAsync(SaveCategoryRequest request)
    {
        var name = request.CategoryName.Trim();
        if (await _db.Categories.AnyAsync(c => c.CategoryName == name))
            return ServiceResult<CategoryDto>.Fail("A category with this name already exists.");

        var category = new Category { CategoryName = name, Description = request.Description?.Trim() };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync();
        return ServiceResult<CategoryDto>.Ok(ToDto(category));
    }

    public async Task<ServiceResult<CategoryDto>> UpdateAsync(int id, SaveCategoryRequest request)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null) return ServiceResult<CategoryDto>.NotFound("Category not found.");

        var name = request.CategoryName.Trim();
        if (await _db.Categories.AnyAsync(c => c.CategoryName == name && c.CategoryId != id))
            return ServiceResult<CategoryDto>.Fail("A category with this name already exists.");

        category.CategoryName = name;
        category.Description = request.Description?.Trim();
        await _db.SaveChangesAsync();
        return ServiceResult<CategoryDto>.Ok(ToDto(category));
    }

    // Categories are never deleted (old reports use them); they are turned off instead.
    public async Task<ServiceResult<CategoryDto>> SetActiveAsync(int id, bool isActive)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category == null) return ServiceResult<CategoryDto>.NotFound("Category not found.");

        category.IsActive = isActive;
        await _db.SaveChangesAsync();
        return ServiceResult<CategoryDto>.Ok(ToDto(category));
    }

    private static CategoryDto ToDto(Category c) => new()
    {
        CategoryId = c.CategoryId,
        CategoryName = c.CategoryName,
        Description = c.Description,
        IsActive = c.IsActive
    };
}
