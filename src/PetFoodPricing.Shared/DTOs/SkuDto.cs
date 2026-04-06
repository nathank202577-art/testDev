using System.ComponentModel.DataAnnotations;

namespace PetFoodPricing.Shared.DTOs;

public class SkuDto
{
    public int Id { get; set; }

    public int FormulaId { get; set; }

    public string? FormulaName { get; set; }

    public int PackageFormatId { get; set; }

    public string? PackageFormatName { get; set; }

    public decimal? PackageFormatBagSizeLbs { get; set; }

    public int? PackageFormatBagsPerBundle { get; set; }

    public decimal? PackageFormatPackConversionCostPerLb { get; set; }

    public int? CustomerId { get; set; }

    public string? CustomerName { get; set; }

    [Required(ErrorMessage = "Customer item number is required.")]
    [MaxLength(100)]
    public string CustomerItemNumber { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
