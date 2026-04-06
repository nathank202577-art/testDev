namespace PetFoodPricing.Shared.DTOs;

public class PricingCalculationRequestDto
{
    public decimal IngredientCostPerLb { get; set; }

    public decimal IngredientMarkupPct { get; set; }

    public decimal YieldFactor { get; set; } = 0.92m;

    public decimal ProductionConversionCostPerLb { get; set; }

    public decimal PackConversionCostPerLb { get; set; }

    public decimal BagSizeLbs { get; set; }

    public int BagsPerBundle { get; set; }

    public decimal VolumeDiscountPct { get; set; }
}
