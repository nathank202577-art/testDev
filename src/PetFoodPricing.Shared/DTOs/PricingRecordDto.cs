using System.ComponentModel.DataAnnotations;
using PetFoodPricing.Shared.Models;

namespace PetFoodPricing.Shared.DTOs;

public class PricingRecordDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Formula is required.")]
    public int FormulaId { get; set; }

    public string? FormulaName { get; set; }

    public int? CustomerId { get; set; }

    public string? CustomerName { get; set; }

    public int? SkuId { get; set; }

    public string? SkuCustomerItemNumber { get; set; }

    [Required(ErrorMessage = "Effective date is required.")]
    public DateTime EffectiveDate { get; set; } = DateTime.Today;

    public DateTime? ExpirationDate { get; set; }

    public PricingRecordType Type { get; set; } = PricingRecordType.Quote;

    public PricingRecordStatus Status { get; set; } = PricingRecordStatus.Draft;

    // ---- Ingredient inputs ----
    public decimal IngredientCostPerLb { get; set; }

    public bool IngredientCostOverridden { get; set; }

    [Range(0, 200, ErrorMessage = "Markup % must be between 0 and 200.")]
    public decimal IngredientMarkupPct { get; set; }

    [Range(0.01, 1.0, ErrorMessage = "Yield factor must be between 0.01 and 1.0.")]
    public decimal YieldFactor { get; set; } = 0.92m;

    // ---- Conversion cost inputs ----
    public decimal ProductionConversionCostPerLb { get; set; }

    public decimal PackConversionCostPerLb { get; set; }

    public bool PackConversionCostOverridden { get; set; }

    // ---- Volume / run rate ----
    public decimal? RunRate { get; set; }

    [Range(0, 100, ErrorMessage = "Volume discount % must be between 0 and 100.")]
    public decimal VolumeDiscountPct { get; set; }

    // ---- Computed outputs ----
    public decimal? TotalCostPerLb { get; set; }

    public decimal? PricePerBag { get; set; }

    public decimal? PricePerBundle { get; set; }

    public decimal? FinalPricePerBundle { get; set; }

    // ---- Package format snapshot ----
    public decimal? BagSizeLbs { get; set; }

    public int? BagsPerBundle { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public string? CreatedBy { get; set; }

    public string? UpdatedBy { get; set; }
}
