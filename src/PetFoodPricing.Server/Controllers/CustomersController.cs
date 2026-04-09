using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetFoodPricing.Server.Data;
using PetFoodPricing.Server.Services;
using PetFoodPricing.Shared.DTOs;
using PetFoodPricing.Shared.Models;

namespace PetFoodPricing.Server.Controllers;

/// <summary>
/// Manages customer records including logo upload to Azure Blob Storage.
/// </summary>
[ApiController]
[Route("api/customers")]
[Authorize(Policy = "AuthenticatedUser")]
[Produces("application/json")]
public class CustomersController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IBlobStorageService _blobStorage;
    private readonly IConfiguration _config;
    private readonly ILogger<CustomersController> _logger;

    /// <summary>Initializes a new instance of <see cref="CustomersController"/>.</summary>
    public CustomersController(
        AppDbContext db,
        IBlobStorageService blobStorage,
        IConfiguration config,
        ILogger<CustomersController> logger)
    {
        _db          = db;
        _blobStorage = blobStorage;
        _config      = config;
        _logger      = logger;
    }

    // ── GET /api/customers ────────────────────────────────────────────────────

    /// <summary>Returns a filtered list of customers.</summary>
    /// <param name="name">Optional case-insensitive partial name filter.</param>
    /// <param name="isActive">When provided, filters by active status.</param>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<CustomerDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<CustomerDto>>> GetAll(
        [FromQuery] string? name,
        [FromQuery] bool? isActive)
    {
        IQueryable<Customer> query = _db.Customers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(name))
            query = query.Where(c => c.Name.Contains(name));

        if (isActive.HasValue)
            query = query.Where(c => c.IsActive == isActive.Value);

        List<CustomerDto> result = await query
            .OrderBy(c => c.Name)
            .Select(c => MapToDto(c))
            .ToListAsync();

        return Ok(result);
    }

    // ── GET /api/customers/{id} ───────────────────────────────────────────────

    /// <summary>Returns a single customer with their formulas, SKUs, and pricing records.</summary>
    /// <param name="id">Customer primary key.</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerDto>> GetById(int id)
    {
        Customer? customer = await _db.Customers
            .AsNoTracking()
            .Include(c => c.Formulas)
            .Include(c => c.SKUs)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (customer is null)
            return NotFound();

        return Ok(MapToDto(customer));
    }

    // ── POST /api/customers ───────────────────────────────────────────────────

    /// <summary>Creates a new customer record.</summary>
    /// <param name="dto">Customer data.</param>
    [HttpPost]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CustomerDto>> Create([FromBody] CustomerDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        Customer customer = MapFromDto(dto);
        customer.CreatedAt = DateTime.UtcNow;
        customer.UpdatedAt = DateTime.UtcNow;

        _db.Customers.Add(customer);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Customer {Id} ({Name}) created.", customer.Id, customer.Name);

        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, MapToDto(customer));
    }

    // ── PUT /api/customers/{id} ───────────────────────────────────────────────

    /// <summary>Updates an existing customer record.</summary>
    /// <param name="id">Customer primary key.</param>
    /// <param name="dto">Updated customer data.</param>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerDto>> Update(int id, [FromBody] CustomerDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        Customer? customer = await _db.Customers.FindAsync(id);

        if (customer is null)
            return NotFound();

        customer.ExternalId   = dto.ExternalId;
        customer.Name         = dto.Name;
        customer.ContactName  = dto.ContactName;
        customer.ContactEmail = dto.ContactEmail;
        customer.ContactPhone = dto.ContactPhone;
        customer.Address      = dto.Address;
        customer.City         = dto.City;
        customer.State        = dto.State;
        customer.Zip          = dto.Zip;
        customer.Notes        = dto.Notes;
        customer.IsActive     = dto.IsActive;
        customer.SourceSystem = dto.SourceSystem;
        customer.UpdatedAt    = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        _logger.LogInformation("Customer {Id} updated.", id);

        return Ok(MapToDto(customer));
    }

    // ── DELETE /api/customers/{id} ────────────────────────────────────────────

    /// <summary>Soft-deletes a customer by marking them as inactive.</summary>
    /// <param name="id">Customer primary key.</param>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        Customer? customer = await _db.Customers.FindAsync(id);

        if (customer is null)
            return NotFound();

        customer.IsActive  = false;
        customer.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        _logger.LogInformation("Customer {Id} soft-deleted.", id);

        return NoContent();
    }

    // ── POST /api/customers/{id}/logo ─────────────────────────────────────────

    /// <summary>Uploads a customer logo to Azure Blob Storage.</summary>
    /// <param name="id">Customer primary key.</param>
    /// <param name="file">The logo image file (jpg, png, webp).</param>
    [HttpPost("{id:int}/logo")]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerDto>> UploadLogo(int id, IFormFile file)
    {
        Customer? customer = await _db.Customers.FindAsync(id);

        if (customer is null)
            return NotFound();

        if (file is null || file.Length == 0)
            return BadRequest("No file provided.");

        string extension   = Path.GetExtension(file.FileName).ToLowerInvariant();
        string[] allowed   = [".jpg", ".jpeg", ".png", ".webp", ".gif"];

        if (!allowed.Contains(extension))
            return BadRequest($"File type '{extension}' is not allowed. Accepted: {string.Join(", ", allowed)}");

        string containerName = _config["BlobStorage:ContainerName"] ?? "customer-logos";
        string blobName      = $"customer-{id}/logo{extension}";

        using Stream stream = file.OpenReadStream();
        string logoUrl = await _blobStorage.UploadAsync(containerName, blobName, stream, file.ContentType);

        customer.LogoUrl   = logoUrl;
        customer.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        _logger.LogInformation("Logo uploaded for customer {Id}: {Url}", id, logoUrl);

        return Ok(MapToDto(customer));
    }

    // ── DELETE /api/customers/{id}/logo ──────────────────────────────────────

    /// <summary>Removes the customer logo from Blob Storage and clears the URL.</summary>
    /// <param name="id">Customer primary key.</param>
    [HttpDelete("{id:int}/logo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteLogo(int id)
    {
        Customer? customer = await _db.Customers.FindAsync(id);

        if (customer is null)
            return NotFound();

        if (!string.IsNullOrWhiteSpace(customer.LogoUrl))
        {
            // Derive blob name from stored URL (last two segments: customer-{id}/logo.ext)
            Uri uri       = new(customer.LogoUrl);
            string[] segs = uri.AbsolutePath.TrimStart('/').Split('/');
            // segs[0] = container, segs[1..] = blob name
            string containerName = _config["BlobStorage:ContainerName"] ?? "customer-logos";
            string blobName      = string.Join("/", segs.Skip(1));

            await _blobStorage.DeleteAsync(containerName, blobName);
        }

        customer.LogoUrl   = null;
        customer.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return NoContent();
    }

    // ── Mapping helpers ───────────────────────────────────────────────────────

    private static CustomerDto MapToDto(Customer c) => new()
    {
        Id            = c.Id,
        ExternalId    = c.ExternalId,
        Name          = c.Name,
        ContactName   = c.ContactName,
        ContactEmail  = c.ContactEmail,
        ContactPhone  = c.ContactPhone,
        Address       = c.Address,
        City          = c.City,
        State         = c.State,
        Zip           = c.Zip,
        Notes         = c.Notes,
        LogoUrl       = c.LogoUrl,
        IsActive      = c.IsActive,
        CreatedAt     = c.CreatedAt,
        UpdatedAt     = c.UpdatedAt,
        SourceSystem  = c.SourceSystem,
    };

    private static Customer MapFromDto(CustomerDto dto) => new()
    {
        ExternalId   = dto.ExternalId,
        Name         = dto.Name,
        ContactName  = dto.ContactName,
        ContactEmail = dto.ContactEmail,
        ContactPhone = dto.ContactPhone,
        Address      = dto.Address,
        City         = dto.City,
        State        = dto.State,
        Zip          = dto.Zip,
        Notes        = dto.Notes,
        LogoUrl      = dto.LogoUrl,
        IsActive     = dto.IsActive,
        SourceSystem = dto.SourceSystem,
    };
}
