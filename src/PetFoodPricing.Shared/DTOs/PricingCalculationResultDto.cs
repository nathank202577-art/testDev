namespace PetFoodPricing.Shared.DTOs;

public class PricingCalculationResultDto
{
    public decimal IngredientCostPerLb { get; set; }

    public decimal IngredientMarkupPct { get; set; }

    public decimal CostAfterMarkupPerLb { get; set; }

    public decimal YieldFactor { get; set; }

    public decimal CostAfterYieldPerLb { get; set; }

    public decimal ProductionConversionCostPerLb { get; set; }

    public decimal PackConversionCostPerLb { get; set; }

    public decimal TotalCostPerLb { get; set; }

    public decimal BagSizeLbs { get; set; }

    public decimal PricePerBag { get; set; }

    public int BagsPerBundle { get; set; }

    public decimal PricePerBundle { get; set; }

    public decimal VolumeDiscountPct { get; set; }

    public decimal VolumeDiscountAmount { get; set; }

    public decimal FinalPricePerBundle { get; set; }
}
