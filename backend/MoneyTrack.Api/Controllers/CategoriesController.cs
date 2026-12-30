using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.EntityFrameworkCore;
using MoneyTrack.Api.Contracts;
using MoneyTrack.Api.Data;
using MoneyTrack.Api.Models;
using MySql.Data.MySqlClient;

namespace MoneyTrack.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/categories")]
public sealed class CategoriesController(MoneyTrackDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<CategoryResponse>>> GetAll(CancellationToken cancellationToken)
    {
        return await OwnedCategories.AsNoTracking().OrderBy(category => category.Type)
            .ThenBy(category => category.Name)
            .Select(category => new CategoryResponse(category.Id, category.Name, category.Type, category.Icon))
            .ToListAsync(cancellationToken);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CategoryResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var category = await OwnedCategories.SingleOrDefaultAsync(category => category.Id == id, cancellationToken);
        return category is null ? NotFound() : ToResponse(category);
    }

    [HttpPost]
    [ProducesResponseType(typeof(CategoryResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<CategoryResponse>> Create(CategoryRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        if (name.Length == 0)
            return BadRequest("Category name must not be blank.");

        var category = new Category { Name = name, Type = request.Type!.Value, UserId = OwnerId, Icon = request.Icon ?? "category" };
        db.Categories.Add(category);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is MySqlException { Number: 1062 })
        {
            return Conflict("A category with the same name and type already exists.");
        }

        return CreatedAtAction(nameof(Get), new { id = category.Id }, ToResponse(category));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CategoryResponse>> Update(int id, CategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await OwnedCategories.SingleOrDefaultAsync(category => category.Id == id, cancellationToken);
        if (category is null)
            return NotFound();

        var name = request.Name.Trim();
        if (name.Length == 0)
            return BadRequest("Category name must not be blank.");

        if (category.Type != request.Type)
            return Conflict("Category type is immutable. Create a category of the other type.");

        category.Name = name;
        if (request.Icon is not null) category.Icon = request.Icon;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is MySqlException { Number: 1062 })
        {
            return Conflict("A category with the same name and type already exists.");
        }

        return ToResponse(category);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var category = await OwnedCategories.SingleOrDefaultAsync(category => category.Id == id, cancellationToken);
        if (category is null)
            return NotFound();

        db.Categories.Remove(category);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is MySqlException { Number: 1451 })
        {
            return Conflict("The category is used by transactions.");
        }

        return NoContent();
    }

    private string OwnerId => User.FindFirstValue(JwtRegisteredClaimNames.Sub)!;
    private IQueryable<Category> OwnedCategories => db.Categories.Where(category => category.UserId == OwnerId);

    private static CategoryResponse ToResponse(Category category) =>
        new(category.Id, category.Name, category.Type, category.Icon);
}


