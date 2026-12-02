using EventHero.Application.Categories;
using EventHero.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventHero.API.Controllers;

// Report types: Security, Medical, Cleaning, Lost Person...
[Route("api/categories")]
[Authorize]
public class CategoriesController : ApiControllerBase
{
    private readonly ICategoryService _categories;

    public CategoriesController(ICategoryService categories) => _categories = categories;

    /// <summary>List categories. Visitors see active ones only; admins can add includeInactive=true.</summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool includeInactive = false) =>
        Ok(await _categories.GetAllAsync(includeInactive && IsAnyAdmin));

    /// <summary>Admin: add a category.</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpPost]
    public async Task<IActionResult> Create(SaveCategoryRequest request) =>
        FromResult(await _categories.CreateAsync(request));

    /// <summary>Admin: rename or describe a category.</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, SaveCategoryRequest request) =>
        FromResult(await _categories.UpdateAsync(id, request));

    /// <summary>Admin: turn a category on or off (it is never deleted, old reports use it).</summary>
    [Authorize(Roles = Roles.AnyAdmin)]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, UpdateCategoryStatusRequest request) =>
        FromResult(await _categories.SetActiveAsync(id, request.IsActive!.Value));
}
