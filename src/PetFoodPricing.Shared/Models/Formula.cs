using System.ComponentModel.DataAnnotations;

namespace PetFoodPricing.Shared.Models;

/// <summary>
/// Represents a pet food formula (diet recipe).  Each formula carries its own
/// ingredient cost per pound and yield factor which drive the pricing calculation chain.
/// </summary>
public class Formula
{
    /// <summary>Internal surrogate primary key.</summary>
    public int Id { get; set; }

    /// <summary>
    /// External identifier from the source system (e.g. Plex formula/BOM number).
    /// Used to correlate with data lake records.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string ExternalId { get; set; } = string.Empty;

    /// <summary>Human-readable formula name (e.g. "Adult Chicken &amp; Rice").</summary>
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Optional extended description or marketing copy for the formula.</summary>
    public string? Description { get; set; }

    /// <summary>
    /// Raw ingredient cost per pound of finished product, before markup.
    /// Sourced from the data lake / purchasing system.
    /// </summary>
    [Range(0.0001, double.MaxValue)]
    public decimal IngredientCostPerLb { get; set; }

    /// <summary>
    /// Optional foreign key linking this formula to a specific customer.
    /// Null indicates a generic (non-customer-specific) formula.
    /// </summary>
    public int? CustomerId { get; set; }

    /// <summary>
    /// Ratio of finished product weight to raw ingredient weight.
    /// Accounts for moisture loss and other production losses.
    /// Default is 0.92 (8 % loss).
    /// </summary>
    [Range(0.01, 1.0)]
    public decimal YieldFactor { get; set; } = 0.92m;

    /// <summary>Whether this formula is currently active and available for pricing.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>UTC timestamp when the record was first created.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>UTC timestamp when the record was last modified.</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Source system identifier (e.g. "Plex", "C5").</summary>
    [MaxLength(50)]
    public string SourceSystem { get; set; } = string.Empty;

    // ---- Navigation properties ----

    /// <summary>Customer that owns this formula, if customer-specific.</summary>
    public Customer? Customer { get; set; }

    /// <summary>All SKUs that use this formula.</summary>
    public ICollection<SKU> SKUs { get; set; } = [];

    /// <summary>All pricing records associated with this formula.</summary>
    public ICollection<PricingRecord> PricingRecords { get; set; } = [];
}
