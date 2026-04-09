using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetFoodPricing.Server.Data;
using PetFoodPricing.Shared.DTOs;
using PetFoodPricing.Shared.Models;

namespace PetFoodPricing.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PackageFormatsController(AppDbContext db, ILogger<PackageFormatsController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<PackageFormatDto>>> GetPackageFormats([FromQuery] bool? isActive)
    {
        var query = db.PackageFormats.AsQueryable();
        if (isActive.HasValue) query = query.Where(p => p.IsActive == isActive.Value);

        var formats = await query.OrderBy(p => p.BagSizeLbs).ToListAsync();
        return Ok(formats.Select(MapToDto));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PackageFormatDto>> GetPackageFormat(int id)
    {
        var format = await db.PackageFormats.FindAsync(id);
        if (format is null) return NotFound();
        return Ok(MapToDto(format));
    }

    [HttpPost]
    public async Task<ActionResult<PackageFormatDto>> CreatePackageFormat([FromBody] PackageFormatDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var format = new PackageFormat
        {
            Name = dto.Name,
            BagSizeLbs = dto.BagSizeLbs,
            BagsPerBundle = dto.BagsPerBundle,
            PackConversionCostPerLb = dto.PackConversionCostPerLb,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.PackageFormats.Add(format);
        await db.SaveChangesAsync();
        logger.LogInformation("Created PackageFormat {Id} ({Name})", format.Id, format.Name);
        return CreatedAtAction(nameof(GetPackageFormat), new { id = format.Id }, MapToDto(format));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdatePackageFormat(int id, [FromBody] PackageFormatDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var format = await db.PackageFormats.FindAsync(id);
        if (format is null) return NotFound();

        format.Name = dto.Name;
        format.BagSizeLbs = dto.BagSizeLbs;
        format.BagsPerBundle = dto.BagsPerBundle;
        format.PackConversionCostPerLb = dto.PackConversionCostPerLb;
        format.IsActive = dto.IsActive;
        format.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        logger.LogInformation("Updated PackageFormat {Id}", id);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeletePackageFormat(int id)
    {
        var format = await db.PackageFormats.FindAsync(id);
        if (format is null) return NotFound();

        var inUse = await db.SKUs.AnyAsync(s => s.PackageFormatId == id && s.IsActive);
        if (inUse)
            return BadRequest(new { error = "Cannot delete a package format that is in use by active SKUs." });

        format.IsActive = false;
        format.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        logger.LogInformation("Soft-deleted PackageFormat {Id}", id);
        return NoContent();
    }

    private static PackageFormatDto MapToDto(PackageFormat p) => new()
    {
        Id = p.Id,
        Name = p.Name,
        BagSizeLbs = p.BagSizeLbs,
        BagsPerBundle = p.BagsPerBundle,
        PackConversionCostPerLb = p.PackConversionCostPerLb,
        IsActive = p.IsActive,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt
    };
}
