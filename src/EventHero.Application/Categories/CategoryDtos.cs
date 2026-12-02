using System.ComponentModel.DataAnnotations;
using EventHero.Application.Common;

namespace EventHero.Application.Categories;

public class SaveCategoryRequest
{
    [Required, StringLength(50, MinimumLength = 2)]
    public string CategoryName { get; set; } = "";

    [StringLength(250)]
    public string? Description { get; set; }
}

public class UpdateCategoryStatusRequest
{
    [Required]
    public bool? IsActive { get; set; }
}

public class CategoryDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}

public interface ICategoryService
{
    Task<IList<CategoryDto>> GetAllAsync(bool includeInactive);
    Task<ServiceResult<CategoryDto>> CreateAsync(SaveCategoryRequest request);
    Task<ServiceResult<CategoryDto>> UpdateAsync(int id, SaveCategoryRequest request);
    Task<ServiceResult<CategoryDto>> SetActiveAsync(int id, bool isActive);
}
