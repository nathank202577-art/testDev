using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetFoodPricing.Server.Data;
using PetFoodPricing.Shared.DTOs;
using PetFoodPricing.Shared.Models;

namespace PetFoodPricing.Server.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SkusController(AppDbContext db, ILogger<SkusController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<SkuDto>>> GetSkus(
        [FromQuery] int? formulaId,
        [FromQuery] int? customerId,
        [FromQuery] bool? isActive)
    {
        var query = db.SKUs
            .Include(s => s.Formula)
            .Include(s => s.PackageFormat)
            .Include(s => s.Customer)
            .AsQueryable();

        if (formulaId.HasValue) query = query.Where(s => s.FormulaId == formulaId.Value);
        if (customerId.HasValue) query = query.Where(s => s.CustomerId == customerId.Value);
        if (isActive.HasValue) query = query.Where(s => s.IsActive == isActive.Value);

        var skus = await query.OrderBy(s => s.CustomerItemNumber).ToListAsync();
        return Ok(skus.Select(MapToDto));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SkuDto>> GetSku(int id)
    {
        var sku = await db.SKUs
            .Include(s => s.Formula)
            .Include(s => s.PackageFormat)
            .Include(s => s.Customer)
            .Include(s => s.PricingRecords)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (sku is null) return NotFound();
        return Ok(MapToDto(sku));
    }

    [HttpPost]
    public async Task<ActionResult<SkuDto>> CreateSku([FromBody] SkuDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var sku = new SKU
        {
            FormulaId = dto.FormulaId,
            PackageFormatId = dto.PackageFormatId,
            CustomerId = dto.CustomerId,
            CustomerItemNumber = dto.CustomerItemNumber,
            Description = dto.Description,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.SKUs.Add(sku);
        await db.SaveChangesAsync();
        logger.LogInformation("Created SKU {SkuId} ({ItemNumber})", sku.Id, sku.CustomerItemNumber);

        await db.Entry(sku).Reference(s => s.Formula).LoadAsync();
        await db.Entry(sku).Reference(s => s.PackageFormat).LoadAsync();
        if (sku.CustomerId.HasValue)
            await db.Entry(sku).Reference(s => s.Customer).LoadAsync();

        return CreatedAtAction(nameof(GetSku), new { id = sku.Id }, MapToDto(sku));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateSku(int id, [FromBody] SkuDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var sku = await db.SKUs.FindAsync(id);
        if (sku is null) return NotFound();

        sku.FormulaId = dto.FormulaId;
        sku.PackageFormatId = dto.PackageFormatId;
        sku.CustomerId = dto.CustomerId;
        sku.CustomerItemNumber = dto.CustomerItemNumber;
        sku.Description = dto.Description;
        sku.IsActive = dto.IsActive;
        sku.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        logger.LogInformation("Updated SKU {SkuId}", id);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteSku(int id)
    {
        var sku = await db.SKUs.FindAsync(id);
        if (sku is null) return NotFound();

        sku.IsActive = false;
        sku.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        logger.LogInformation("Soft-deleted SKU {SkuId}", id);
        return NoContent();
    }

    private static SkuDto MapToDto(SKU s) => new()
    {
        Id = s.Id,
        FormulaId = s.FormulaId,
        FormulaName = s.Formula?.Name,
        PackageFormatId = s.PackageFormatId,
        PackageFormatName = s.PackageFormat?.Name,
        BagSizeLbs = s.PackageFormat?.BagSizeLbs ?? 0,
        BagsPerBundle = s.PackageFormat?.BagsPerBundle ?? 0,
        CustomerId = s.CustomerId,
        CustomerName = s.Customer?.Name,
        CustomerItemNumber = s.CustomerItemNumber,
        Description = s.Description,
        IsActive = s.IsActive,
        CreatedAt = s.CreatedAt,
        UpdatedAt = s.UpdatedAt
    };
}
