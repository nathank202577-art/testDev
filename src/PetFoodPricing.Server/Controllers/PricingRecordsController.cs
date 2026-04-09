using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetFoodPricing.Server.Data;
using PetFoodPricing.Shared.DTOs;
using PetFoodPricing.Shared.Models;
using PetFoodPricing.Shared.Services;

namespace PetFoodPricing.Server.Controllers;

[ApiController]
[Route("api/pricing-records")]
public class PricingRecordsController(
    AppDbContext db,
    PricingCalculationService calculator,
    ILogger<PricingRecordsController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<PricingRecordDto>>> GetPricingRecords(
        [FromQuery] int? formulaId,
        [FromQuery] int? customerId,
        [FromQuery] string? type,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = db.PricingRecords
            .Include(p => p.Formula)
            .Include(p => p.SKU).ThenInclude(s => s!.PackageFormat)
            .Include(p => p.Customer)
            .AsQueryable();

        if (formulaId.HasValue) query = query.Where(p => p.FormulaId == formulaId.Value);
        if (customerId.HasValue) query = query.Where(p => p.CustomerId == customerId.Value);
        if (!string.IsNullOrEmpty(type) && Enum.TryParse<PricingRecordType>(type, true, out var t))
            query = query.Where(p => p.Type == t);
        if (!string.IsNullOrEmpty(status) && Enum.TryParse<PricingRecordStatus>(status, true, out var s))
            query = query.Where(p => p.Status == s);

        var records = await query
            .OrderByDescending(p => p.EffectiveDate)
            .ThenByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(records.Select(MapToDto));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PricingRecordDto>> GetPricingRecord(int id)
    {
        var record = await db.PricingRecords
            .Include(p => p.Formula)
            .Include(p => p.SKU).ThenInclude(s => s!.PackageFormat)
            .Include(p => p.Customer)
            .Include(p => p.VolumeDiscountTiers)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (record is null) return NotFound();
        return Ok(MapToDto(record));
    }

    [HttpGet("active/{formulaId:int}")]
    public async Task<ActionResult<PricingRecordDto>> GetActivePricing(int formulaId)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var record = await db.PricingRecords
            .Include(p => p.Formula)
            .Include(p => p.SKU).ThenInclude(s => s!.PackageFormat)
            .Include(p => p.Customer)
            .Where(p => p.FormulaId == formulaId
                        && p.Status == PricingRecordStatus.Published
                        && p.EffectiveDate <= today)
            .OrderByDescending(p => p.EffectiveDate)
            .FirstOrDefaultAsync();

        if (record is null) return NotFound();
        return Ok(MapToDto(record));
    }

    [HttpPost]
    public async Task<ActionResult<PricingRecordDto>> CreateDraft([FromBody] PricingRecordDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var userName = User.Identity?.Name ?? "system";
        var record = new PricingRecord
        {
            FormulaId = dto.FormulaId,
            SKUId = dto.SKUId,
            CustomerId = dto.CustomerId,
            Type = dto.Type,
            Status = PricingRecordStatus.Draft,
            EffectiveDate = dto.EffectiveDate,
            Notes = dto.Notes,
            IngredientCostPerLb = dto.IngredientCostPerLb,
            IngredientMarkupPct = dto.IngredientMarkupPct,
            ProductionConversionCostPerLb = dto.ProductionConversionCostPerLb,
            PackConversionCostPerLb = dto.PackConversionCostPerLb,
            YieldFactor = dto.YieldFactor,
            BagSizeLbs = dto.BagSizeLbs,
            BagsPerBundle = dto.BagsPerBundle,
            RunRatePerDay = dto.RunRatePerDay,
            TotalCostPerLb = dto.TotalCostPerLb,
            PricePerBag = dto.PricePerBag,
            PricePerBundle = dto.PricePerBundle,
            VolumeDiscountPct = dto.VolumeDiscountPct,
            FinalPricePerBundle = dto.FinalPricePerBundle,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedBy = userName
        };

        db.PricingRecords.Add(record);
        await db.SaveChangesAsync();
        logger.LogInformation("Created draft PricingRecord {Id} for Formula {FormulaId}", record.Id, record.FormulaId);
        return CreatedAtAction(nameof(GetPricingRecord), new { id = record.Id }, MapToDto(record));
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateDraft(int id, [FromBody] PricingRecordDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var record = await db.PricingRecords.FindAsync(id);
        if (record is null) return NotFound();
        if (record.Status != PricingRecordStatus.Draft)
            return BadRequest(new { error = "Only Draft records can be updated." });

        record.FormulaId = dto.FormulaId;
        record.SKUId = dto.SKUId;
        record.CustomerId = dto.CustomerId;
        record.EffectiveDate = dto.EffectiveDate;
        record.Notes = dto.Notes;
        record.IngredientCostPerLb = dto.IngredientCostPerLb;
        record.IngredientMarkupPct = dto.IngredientMarkupPct;
        record.ProductionConversionCostPerLb = dto.ProductionConversionCostPerLb;
        record.PackConversionCostPerLb = dto.PackConversionCostPerLb;
        record.YieldFactor = dto.YieldFactor;
        record.BagSizeLbs = dto.BagSizeLbs;
        record.BagsPerBundle = dto.BagsPerBundle;
        record.RunRatePerDay = dto.RunRatePerDay;
        record.TotalCostPerLb = dto.TotalCostPerLb;
        record.PricePerBag = dto.PricePerBag;
        record.PricePerBundle = dto.PricePerBundle;
        record.VolumeDiscountPct = dto.VolumeDiscountPct;
        record.FinalPricePerBundle = dto.FinalPricePerBundle;
        record.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        logger.LogInformation("Updated draft PricingRecord {Id}", id);
        return NoContent();
    }

    [HttpPost("{id:int}/publish")]
    public async Task<IActionResult> Publish(int id)
    {
        var record = await db.PricingRecords.FindAsync(id);
        if (record is null) return NotFound();
        if (record.Status != PricingRecordStatus.Draft)
            return BadRequest(new { error = "Only Draft records can be published." });

        // One published record per formula per effective date
        var conflict = await db.PricingRecords.AnyAsync(p =>
            p.Id != id
            && p.FormulaId == record.FormulaId
            && p.EffectiveDate == record.EffectiveDate
            && p.Status == PricingRecordStatus.Published);

        if (conflict)
            return Conflict(new { error = "A published record already exists for this formula and effective date." });

        var userName = User.Identity?.Name ?? "system";
        record.Status = PricingRecordStatus.Published;
        record.PublishedAt = DateTime.UtcNow;
        record.PublishedBy = userName;
        record.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        logger.LogInformation("Published PricingRecord {Id}", id);
        return NoContent();
    }

    [HttpPost("{id:int}/clone")]
    public async Task<ActionResult<PricingRecordDto>> Clone(int id)
    {
        var source = await db.PricingRecords
            .Include(p => p.VolumeDiscountTiers)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (source is null) return NotFound();

        var userName = User.Identity?.Name ?? "system";
        var clone = new PricingRecord
        {
            FormulaId = source.FormulaId,
            SKUId = source.SKUId,
            CustomerId = source.CustomerId,
            Type = source.Type,
            Status = PricingRecordStatus.Draft,
            EffectiveDate = source.EffectiveDate,
            Notes = $"Cloned from #{source.Id} — {source.Notes}",
            IngredientCostPerLb = source.IngredientCostPerLb,
            IngredientMarkupPct = source.IngredientMarkupPct,
            ProductionConversionCostPerLb = source.ProductionConversionCostPerLb,
            PackConversionCostPerLb = source.PackConversionCostPerLb,
            YieldFactor = source.YieldFactor,
            BagSizeLbs = source.BagSizeLbs,
            BagsPerBundle = source.BagsPerBundle,
            RunRatePerDay = source.RunRatePerDay,
            TotalCostPerLb = source.TotalCostPerLb,
            PricePerBag = source.PricePerBag,
            PricePerBundle = source.PricePerBundle,
            VolumeDiscountPct = source.VolumeDiscountPct,
            FinalPricePerBundle = source.FinalPricePerBundle,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow,
            CreatedBy = userName
        };

        db.PricingRecords.Add(clone);
        await db.SaveChangesAsync();
        logger.LogInformation("Cloned PricingRecord {SourceId} to {CloneId}", id, clone.Id);
        return CreatedAtAction(nameof(GetPricingRecord), new { id = clone.Id }, MapToDto(clone));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var record = await db.PricingRecords.FindAsync(id);
        if (record is null) return NotFound();
        if (record.Status != PricingRecordStatus.Draft)
            return BadRequest(new { error = "Only Draft records can be deleted." });

        db.PricingRecords.Remove(record);
        await db.SaveChangesAsync();
        logger.LogInformation("Deleted draft PricingRecord {Id}", id);
        return NoContent();
    }

    [HttpPost("calculate")]
    public ActionResult<PricingCalculationResultDto> Calculate([FromBody] PricingCalculationRequestDto request)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var result = calculator.Calculate(request);
        return Ok(result);
    }

    [HttpGet("{id:int}/export/pdf")]
    public IActionResult ExportPdf(int id)
    {
        logger.LogInformation("PDF export requested for PricingRecord {Id}", id);
        return Ok(new { message = "PDF export not yet implemented.", recordId = id });
    }

    [HttpGet("{id:int}/export/xlsx")]
    public IActionResult ExportXlsx(int id)
    {
        logger.LogInformation("XLSX export requested for PricingRecord {Id}", id);
        return Ok(new { message = "Excel export not yet implemented.", recordId = id });
    }

    private static PricingRecordDto MapToDto(PricingRecord p) => new()
    {
        Id = p.Id,
        FormulaId = p.FormulaId,
        FormulaName = p.Formula?.Name,
        SKUId = p.SKUId,
        SkuItemNumber = p.SKU?.CustomerItemNumber,
        CustomerId = p.CustomerId,
        CustomerName = p.Customer?.Name,
        Type = p.Type,
        Status = p.Status,
        EffectiveDate = p.EffectiveDate,
        Notes = p.Notes,
        IngredientCostPerLb = p.IngredientCostPerLb,
        IngredientMarkupPct = p.IngredientMarkupPct,
        ProductionConversionCostPerLb = p.ProductionConversionCostPerLb,
        PackConversionCostPerLb = p.PackConversionCostPerLb,
        YieldFactor = p.YieldFactor,
        BagSizeLbs = p.BagSizeLbs,
        BagsPerBundle = p.BagsPerBundle,
        RunRatePerDay = p.RunRatePerDay,
        TotalCostPerLb = p.TotalCostPerLb,
        PricePerBag = p.PricePerBag,
        PricePerBundle = p.PricePerBundle,
        VolumeDiscountPct = p.VolumeDiscountPct,
        FinalPricePerBundle = p.FinalPricePerBundle,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt,
        CreatedBy = p.CreatedBy,
        PublishedAt = p.PublishedAt,
        PublishedBy = p.PublishedBy
    };
}
