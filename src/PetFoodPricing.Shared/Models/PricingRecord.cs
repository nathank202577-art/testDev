using System.ComponentModel.DataAnnotations;

namespace PetFoodPricing.Shared.Models;

/// <summary>
/// A complete pricing snapshot for a formula/SKU combination at a specific effective date.
/// Captures all inputs used in the calculation chain as well as the computed outputs,
/// so that historical prices can be reproduced exactly without re-running calculations.
/// </summary>
public class PricingRecord
{
    /// <summary>Internal surrogate primary key.</summary>
    public int Id { get; set; }

    /// <summary>Foreign key to the formula this record prices.</summary>
    public int FormulaId { get; set; }

    /// <summary>Optional foreign key to the specific SKU being priced.</summary>
    public int? SKUId { get; set; }

    /// <summary>Optional foreign key to the customer this pricing applies to.</summary>
    public int? CustomerId { get; set; }

    /// <summary>Whether this record is a quote or an internal cost calculation.</summary>
    public PricingRecordType Type { get; set; }

    /// <summary>Lifecycle status of this record.</summary>
    public PricingRecordStatus Status { get; set; } = PricingRecordStatus.Draft;

    /// <summary>
    /// The date from which this pricing is considered effective.
    /// Only one published record per formula per effective date is allowed.
    /// </summary>
    public DateOnly EffectiveDate { get; set; }

    /// <summary>Free-form notes about this pricing record (e.g. rationale for changes).</summary>
    public string? Notes { get; set; }

    // ---- Pricing inputs (snapshotted at calculation time) ----

    /// <summary>Raw ingredient cost per pound at the time of calculation.</summary>
    [Range(0, double.MaxValue)]
    public decimal IngredientCostPerLb { get; set; }

    /// <summary>Markup percentage applied to ingredient cost (e.g. 15 for 15%).</summary>
    [Range(0, double.MaxValue)]
    public decimal IngredientMarkupPct { get; set; }

    /// <summary>Production / processing conversion cost per pound of finished product.</summary>
    [Range(0, double.MaxValue)]
    public decimal ProductionConversionCostPerLb { get; set; }

    /// <summary>Packaging conversion cost per pound (from the selected package format).</summary>
    [Range(0, double.MaxValue)]
    public decimal PackConversionCostPerLb { get; set; }

    /// <summary>Yield factor used in this calculation (finished weight / raw weight).</summary>
    [Range(0.01, 1.0)]
    public decimal YieldFactor { get; set; }

    /// <summary>Bag size in pounds used in this calculation.</summary>
    [Range(0.0001, double.MaxValue)]
    public decimal BagSizeLbs { get; set; }

    /// <summary>Number of bags per bundle used in this calculation.</summary>
    [Range(1, int.MaxValue)]
    public int BagsPerBundle { get; set; }

    /// <summary>
    /// Customer's expected run rate in units (bundles) per day.
    /// Used to determine which volume discount tier applies.
    /// </summary>
    [Range(0, double.MaxValue)]
    public decimal RunRatePerDay { get; set; }

    // ---- Pricing outputs (computed and stored for auditability) ----

    /// <summary>
    /// Total fully-loaded cost per pound of finished product.
    /// = (IngredientCostPerLb * (1 + IngredientMarkupPct/100) / YieldFactor)
    ///   + ProductionConversionCostPerLb + PackConversionCostPerLb
    /// </summary>
    public decimal TotalCostPerLb { get; set; }

    /// <summary>Price per individual bag = TotalCostPerLb * BagSizeLbs.</summary>
    public decimal PricePerBag { get; set; }

    /// <summary>Price per bundle before volume discount = PricePerBag * BagsPerBundle.</summary>
    public decimal PricePerBundle { get; set; }

    /// <summary>Volume discount percentage applied based on the customer's run rate (0–100).</summary>
    [Range(0, 100)]
    public decimal VolumeDiscountPct { get; set; }

    /// <summary>
    /// Final net price per bundle after volume discount.
    /// = PricePerBundle * (1 - VolumeDiscountPct / 100)
    /// </summary>
    public decimal FinalPricePerBundle { get; set; }

    // ---- Metadata ----

    /// <summary>UTC timestamp when this record was created.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>UTC timestamp when this record was last modified.</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Identity of the user who created this record.</summary>
    [MaxLength(200)]
    public string CreatedBy { get; set; } = string.Empty;

    /// <summary>UTC timestamp when this record was published, if applicable.</summary>
    public DateTime? PublishedAt { get; set; }

    /// <summary>Identity of the user who published this record, if applicable.</summary>
    [MaxLength(200)]
    public string? PublishedBy { get; set; }

    // ---- Navigation properties ----

    /// <summary>The formula being priced.</summary>
    public Formula Formula { get; set; } = null!;

    /// <summary>The specific SKU being priced, if applicable.</summary>
    public SKU? SKU { get; set; }

    /// <summary>The customer this pricing is for, if applicable.</summary>
    public Customer? Customer { get; set; }

    /// <summary>Volume discount tiers associated with this pricing record.</summary>
    public ICollection<VolumeDiscountTier> VolumeDiscountTiers { get; set; } = [];
}
