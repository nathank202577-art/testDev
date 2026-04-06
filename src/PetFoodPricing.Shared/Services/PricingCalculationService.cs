using PetFoodPricing.Shared.DTOs;

namespace PetFoodPricing.Shared.Services;

/// <summary>
/// Encapsulates the pet food pricing calculation chain, converting raw ingredient
/// costs into a final per-bundle price by applying markup, yield loss, production
/// conversion, packaging conversion, and volume discounts in the correct order.
/// </summary>
public class PricingCalculationService
{
    /// <summary>
    /// Executes the full pricing calculation chain for the supplied inputs and
    /// returns a result object that captures every intermediate step for auditability.
    /// </summary>
    /// <param name="request">All inputs needed to perform the calculation.</param>
    /// <returns>
    /// A <see cref="PricingCalculationResultDto"/> containing both the intermediate
    /// per-pound cost steps and the final per-bag / per-bundle prices.
    /// </returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <see cref="PricingCalculationRequestDto.YieldFactor"/> is zero or negative,
    /// which would produce a division-by-zero or nonsensical result.
    /// </exception>
    public PricingCalculationResultDto Calculate(PricingCalculationRequestDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.YieldFactor <= 0m)
            throw new ArgumentOutOfRangeException(nameof(request),
                "YieldFactor must be greater than zero.");

        if (request.BagSizeLbs <= 0m)
            throw new ArgumentOutOfRangeException(nameof(request),
                "BagSizeLbs must be greater than zero.");

        if (request.BagsPerBundle < 1)
            throw new ArgumentOutOfRangeException(nameof(request),
                "BagsPerBundle must be at least 1.");

        // Step 1 — Apply ingredient markup
        // MarkedUpIngredientCost = IngredientCostPerLb * (1 + IngredientMarkupPct / 100)
        decimal markedUpIngredientCost =
            request.IngredientCostPerLb * (1m + request.IngredientMarkupPct / 100m);

        // Step 2 — Adjust for yield loss
        // CostAfterYield = MarkedUpIngredientCost / YieldFactor
        decimal costAfterYield = markedUpIngredientCost / request.YieldFactor;

        // Step 3 — Add production conversion cost
        // CostAfterProduction = CostAfterYield + ProductionConversionCostPerLb
        decimal costAfterProduction = costAfterYield + request.ProductionConversionCostPerLb;

        // Step 4 — Add packaging conversion cost
        // TotalCostPerLb = CostAfterProduction + PackConversionCostPerLb
        decimal totalCostPerLb = costAfterProduction + request.PackConversionCostPerLb;

        // Step 5 — Price per bag
        // PricePerBag = TotalCostPerLb * BagSizeLbs
        decimal pricePerBag = totalCostPerLb * request.BagSizeLbs;

        // Step 6 — Price per bundle (before discount)
        // PricePerBundle = PricePerBag * BagsPerBundle
        decimal pricePerBundle = pricePerBag * request.BagsPerBundle;

        // Step 7 — Apply volume discount
        // FinalPricePerBundle = PricePerBundle * (1 - VolumeDiscountPct / 100)
        decimal volumeDiscountAmount = pricePerBundle * (request.VolumeDiscountPct / 100m);
        decimal finalPricePerBundle = pricePerBundle - volumeDiscountAmount;

        return new PricingCalculationResultDto
        {
            IngredientCostPerLb          = request.IngredientCostPerLb,
            IngredientMarkupPct          = request.IngredientMarkupPct,
            CostAfterMarkupPerLb         = markedUpIngredientCost,
            YieldFactor                  = request.YieldFactor,
            CostAfterYieldPerLb          = costAfterYield,
            ProductionConversionCostPerLb = request.ProductionConversionCostPerLb,
            PackConversionCostPerLb      = request.PackConversionCostPerLb,
            TotalCostPerLb               = totalCostPerLb,
            BagSizeLbs                   = request.BagSizeLbs,
            PricePerBag                  = pricePerBag,
            BagsPerBundle                = request.BagsPerBundle,
            PricePerBundle               = pricePerBundle,
            VolumeDiscountPct            = request.VolumeDiscountPct,
            VolumeDiscountAmount         = volumeDiscountAmount,
            FinalPricePerBundle          = finalPricePerBundle,
        };
    }
}
