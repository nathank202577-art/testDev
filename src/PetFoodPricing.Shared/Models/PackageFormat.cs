using System.ComponentModel.DataAnnotations;

namespace PetFoodPricing.Shared.Models;

/// <summary>
/// Defines a bag size / packaging configuration used when computing per-bag
/// and per-bundle prices.
/// </summary>
public class PackageFormat
{
    /// <summary>Internal surrogate primary key.</summary>
    public int Id { get; set; }

    /// <summary>Descriptive name for the package format (e.g. "30 lb Bag / 4-Pack Bundle").</summary>
    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Net weight of a single bag in pounds.</summary>
    [Range(0.0001, double.MaxValue)]
    public decimal BagSizeLbs { get; set; }

    /// <summary>Number of bags per sellable bundle / pallet tier.</summary>
    [Range(1, int.MaxValue)]
    public int BagsPerBundle { get; set; }

    /// <summary>
    /// Additional conversion cost per pound of product attributable to this
    /// package format (e.g. specialty bag material cost, labelling).
    /// </summary>
    [Range(0, double.MaxValue)]
    public decimal PackConversionCostPerLb { get; set; }

    /// <summary>Whether this package format is available for selection on new SKUs.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>UTC timestamp when the record was first created.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>UTC timestamp when the record was last modified.</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
