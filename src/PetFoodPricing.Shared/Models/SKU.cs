using System.ComponentModel.DataAnnotations;

namespace PetFoodPricing.Shared.Models;

/// <summary>
/// A Stock Keeping Unit that links a <see cref="Formula"/> to a <see cref="PackageFormat"/>,
/// optionally scoped to a specific <see cref="Customer"/>.
/// Each SKU carries a customer-facing item number used on quotes and invoices.
/// </summary>
public class SKU
{
    /// <summary>Internal surrogate primary key.</summary>
    public int Id { get; set; }

    /// <summary>Foreign key to the formula (diet) used for this SKU.</summary>
    public int FormulaId { get; set; }

    /// <summary>Foreign key to the packaging configuration for this SKU.</summary>
    public int PackageFormatId { get; set; }

    /// <summary>
    /// Optional foreign key to the customer this SKU is sold to.
    /// Null indicates a generic (non-customer-specific) SKU.
    /// </summary>
    public int? CustomerId { get; set; }

    /// <summary>
    /// Customer-facing item / part number used on purchase orders and invoices.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string CustomerItemNumber { get; set; } = string.Empty;

    /// <summary>Optional human-readable description for the SKU.</summary>
    [MaxLength(500)]
    public string? Description { get; set; }

    /// <summary>Whether this SKU is currently active and available for quoting.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>UTC timestamp when the record was first created.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>UTC timestamp when the record was last modified.</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // ---- Navigation properties ----

    /// <summary>The formula used by this SKU.</summary>
    public Formula Formula { get; set; } = null!;

    /// <summary>The packaging configuration used by this SKU.</summary>
    public PackageFormat PackageFormat { get; set; } = null!;

    /// <summary>The customer this SKU belongs to, if customer-specific.</summary>
    public Customer? Customer { get; set; }

    /// <summary>All pricing records associated with this SKU.</summary>
    public ICollection<PricingRecord> PricingRecords { get; set; } = [];
}
