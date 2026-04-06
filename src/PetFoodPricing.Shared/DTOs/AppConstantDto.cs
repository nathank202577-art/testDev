using System.ComponentModel.DataAnnotations;

namespace PetFoodPricing.Shared.DTOs;

public class AppConstantDto
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Key { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Value { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Required]
    [MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime UpdatedAt { get; set; }

    [MaxLength(200)]
    public string UpdatedBy { get; set; } = string.Empty;
}
