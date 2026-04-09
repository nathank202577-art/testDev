using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetFoodPricing.Server.Data;
using PetFoodPricing.Shared.DTOs;

namespace PetFoodPricing.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ConstantsController(AppDbContext db, ILogger<ConstantsController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<AppConstantDto>>> GetConstants([FromQuery] string? category)
    {
        var query = db.AppConstants.Where(c => c.IsActive);
        if (!string.IsNullOrEmpty(category))
            query = query.Where(c => c.Category == category);

        var constants = await query.OrderBy(c => c.Category).ThenBy(c => c.Key).ToListAsync();
        return Ok(constants.Select(MapToDto));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AppConstantDto>> GetConstant(int id)
    {
        var constant = await db.AppConstants.FindAsync(id);
        if (constant is null) return NotFound();
        return Ok(MapToDto(constant));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateConstant(int id, [FromBody] AppConstantDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var constant = await db.AppConstants.FindAsync(id);
        if (constant is null) return NotFound();

        var userName = User.Identity?.Name ?? "system";
        constant.Value = dto.Value;
        constant.Description = dto.Description;
        constant.UpdatedAt = DateTime.UtcNow;
        constant.UpdatedBy = userName;

        await db.SaveChangesAsync();
        logger.LogInformation("Updated constant {Key} by {User}", constant.Key, userName);
        return NoContent();
    }

    private static AppConstantDto MapToDto(PetFoodPricing.Shared.Models.AppConstant c) => new()
    {
        Id = c.Id,
        Key = c.Key,
        Value = c.Value,
        Description = c.Description,
        Category = c.Category,
        IsActive = c.IsActive,
        UpdatedAt = c.UpdatedAt,
        UpdatedBy = c.UpdatedBy
    };
}
