using System.ComponentModel.DataAnnotations;

namespace PetFoodPricing.Shared.Models;

/// <summary>
/// A volume discount tier associated with a <see cref="PricingRecord"/>.
/// Tiers are evaluated against the customer's <c>RunRatePerDay</c> to determine
/// which <c>DiscountPct</c> applies to the final bundle price.
/// </summary>
public class VolumeDiscountTier
{
    /// <summary>Internal surrogate primary key.</summary>
    public int Id { get; set; }

    /// <summary>Foreign key to the pricing record that owns this tier.</summary>
    public int PricingRecordId { get; set; }

    /// <summary>Inclusive lower bound (units/bundles per day) that triggers this tier.</summary>
    [Range(0, int.MaxValue)]
    public int MinUnitsPerDay { get; set; }

    /// <summary>
    /// Inclusive upper bound (units/bundles per day) for this tier.
    /// Null indicates this is the open-ended top tier (no maximum).
    /// </summary>
    public int? MaxUnitsPerDay { get; set; }

    /// <summary>
    /// Discount percentage applied to <see cref="PricingRecord.PricePerBundle"/>
    /// when the customer's run rate falls within this tier (0–100).
    /// </summary>
    [Range(0, 100)]
    public decimal DiscountPct { get; set; }

    // ---- Navigation properties ----

    /// <summary>The pricing record that owns this tier.</summary>
    public PricingRecord PricingRecord { get; set; } = null!;
}
