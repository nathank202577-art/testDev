using System.ComponentModel.DataAnnotations;

namespace PetFoodPricing.Shared.DTOs;

public class PackageFormatDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Name is required.")]
    [MaxLength(150)]
    public string Name { get; set; } = string.Empty;

    [Range(0.0001, double.MaxValue, ErrorMessage = "Bag size must be greater than zero.")]
    public decimal BagSizeLbs { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Bags per bundle must be at least 1.")]
    public int BagsPerBundle { get; set; }

    [Range(0, double.MaxValue, ErrorMessage = "Pack conversion cost cannot be negative.")]
    public decimal PackConversionCostPerLb { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
