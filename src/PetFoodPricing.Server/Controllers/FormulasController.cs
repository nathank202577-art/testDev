using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetFoodPricing.Server.Data;
using PetFoodPricing.Shared.DTOs;
using PetFoodPricing.Shared.Models;

namespace PetFoodPricing.Server.Controllers;

/// <summary>
/// Manages formula (diet recipe) records and their associations with SKUs and pricing records.
/// </summary>
[ApiController]
[Route("api/formulas")]
[Authorize(Policy = "AuthenticatedUser")]
[Produces("application/json")]
public class FormulasController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<FormulasController> _logger;

    /// <summary>Initializes a new instance of <see cref="FormulasController"/>.</summary>
    public FormulasController(AppDbContext db, ILogger<FormulasController> logger)
    {
        _db     = db;
        _logger = logger;
    }

    // ── GET /api/formulas ─────────────────────────────────────────────────────

    /// <summary>Returns a filtered list of formulas.</summary>
    /// <param name="customerId">Optional filter by owning customer.</param>
    /// <param name="isActive">Optional filter by active status.</param>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<FormulaDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<FormulaDto>>> GetAll(
        [FromQuery] int? customerId,
        [FromQuery] bool? isActive)
    {
        IQueryable<Formula> query = _db.Formulas
            .AsNoTracking()
            .Include(f => f.Customer);

        if (customerId.HasValue)
            query = query.Where(f => f.CustomerId == customerId.Value);

        if (isActive.HasValue)
            query = query.Where(f => f.IsActive == isActive.Value);

        List<FormulaDto> result = await query
            .OrderBy(f => f.Name)
            .Select(f => MapToDto(f))
            .ToListAsync();

        return Ok(result);
    }

    // ── GET /api/formulas/{id} ────────────────────────────────────────────────

    /// <summary>Returns a single formula with its SKUs and pricing records.</summary>
    /// <param name="id">Formula primary key.</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(FormulaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FormulaDto>> GetById(int id)
    {
        Formula? formula = await _db.Formulas
            .AsNoTracking()
            .Include(f => f.Customer)
            .Include(f => f.SKUs)
            .Include(f => f.PricingRecords)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (formula is null)
            return NotFound();

        return Ok(MapToDto(formula));
    }

    // ── POST /api/formulas ────────────────────────────────────────────────────

    /// <summary>Creates a new formula record.</summary>
    /// <param name="dto">Formula data.</param>
    [HttpPost]
    [ProducesResponseType(typeof(FormulaDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<FormulaDto>> Create([FromBody] FormulaDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        Formula formula = MapFromDto(dto);
        formula.CreatedAt = DateTime.UtcNow;
        formula.UpdatedAt = DateTime.UtcNow;

        _db.Formulas.Add(formula);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Formula {Id} ({Name}) created.", formula.Id, formula.Name);

        // Re-load with navigation for response
        Formula? created = await _db.Formulas
            .AsNoTracking()
            .Include(f => f.Customer)
            .FirstOrDefaultAsync(f => f.Id == formula.Id);

        return CreatedAtAction(nameof(GetById), new { id = formula.Id }, MapToDto(created!));
    }

    // ── PUT /api/formulas/{id} ────────────────────────────────────────────────

    /// <summary>Updates an existing formula record.</summary>
    /// <param name="id">Formula primary key.</param>
    /// <param name="dto">Updated formula data.</param>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(FormulaDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FormulaDto>> Update(int id, [FromBody] FormulaDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        Formula? formula = await _db.Formulas
            .Include(f => f.Customer)
            .FirstOrDefaultAsync(f => f.Id == id);

        if (formula is null)
            return NotFound();

        formula.ExternalId          = dto.ExternalId;
        formula.Name                = dto.Name;
        formula.Description         = dto.Description;
        formula.IngredientCostPerLb = dto.IngredientCostPerLb;
        formula.CustomerId          = dto.CustomerId;
        formula.YieldFactor         = dto.YieldFactor;
        formula.IsActive            = dto.IsActive;
        formula.SourceSystem        = dto.SourceSystem;
        formula.UpdatedAt           = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        _logger.LogInformation("Formula {Id} updated.", id);

        // Reload customer nav
        await _db.Entry(formula).Reference(f => f.Customer).LoadAsync();

        return Ok(MapToDto(formula));
    }

    // ── DELETE /api/formulas/{id} ─────────────────────────────────────────────

    /// <summary>Soft-deletes a formula by marking it as inactive.</summary>
    /// <param name="id">Formula primary key.</param>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        Formula? formula = await _db.Formulas.FindAsync(id);

        if (formula is null)
            return NotFound();

        formula.IsActive  = false;
        formula.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        _logger.LogInformation("Formula {Id} soft-deleted.", id);

        return NoContent();
    }

    // ── Mapping helpers ───────────────────────────────────────────────────────

    private static FormulaDto MapToDto(Formula f) => new()
    {
        Id                  = f.Id,
        ExternalId          = f.ExternalId,
        Name                = f.Name,
        Description         = f.Description,
        IngredientCostPerLb = f.IngredientCostPerLb,
        CustomerId          = f.CustomerId,
        CustomerName        = f.Customer?.Name,
        YieldFactor         = f.YieldFactor,
        IsActive            = f.IsActive,
        CreatedAt           = f.CreatedAt,
        UpdatedAt           = f.UpdatedAt,
        SourceSystem        = f.SourceSystem,
    };

    private static Formula MapFromDto(FormulaDto dto) => new()
    {
        ExternalId          = dto.ExternalId,
        Name                = dto.Name,
        Description         = dto.Description,
        IngredientCostPerLb = dto.IngredientCostPerLb,
        CustomerId          = dto.CustomerId,
        YieldFactor         = dto.YieldFactor,
        IsActive            = dto.IsActive,
        SourceSystem        = dto.SourceSystem,
    };
}
