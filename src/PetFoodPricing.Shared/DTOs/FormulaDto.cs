using System.ComponentModel.DataAnnotations;

namespace PetFoodPricing.Shared.DTOs;

public class FormulaDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "External ID is required.")]
    [MaxLength(100)]
    public string ExternalId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Formula name is required.")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Range(0.0001, double.MaxValue, ErrorMessage = "Ingredient cost must be greater than zero.")]
    public decimal IngredientCostPerLb { get; set; }

    public int? CustomerId { get; set; }

    public string? CustomerName { get; set; }

    [Range(0.01, 1.0, ErrorMessage = "Yield factor must be between 0.01 and 1.0.")]
    public decimal YieldFactor { get; set; } = 0.92m;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    [MaxLength(50)]
    public string SourceSystem { get; set; } = string.Empty;
}
