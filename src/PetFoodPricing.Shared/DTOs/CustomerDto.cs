using System.ComponentModel.DataAnnotations;

namespace PetFoodPricing.Shared.DTOs;

public class CustomerDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "External ID is required.")]
    [MaxLength(100)]
    public string ExternalId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Customer name is required.")]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(150)]
    public string ContactName { get; set; } = string.Empty;

    [MaxLength(254)]
    [EmailAddress(ErrorMessage = "Invalid email address.")]
    public string ContactEmail { get; set; } = string.Empty;

    [MaxLength(30)]
    public string ContactPhone { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Address { get; set; } = string.Empty;

    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [MaxLength(50)]
    public string State { get; set; } = string.Empty;

    [MaxLength(20)]
    public string Zip { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public string? LogoUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    [MaxLength(50)]
    public string SourceSystem { get; set; } = "C5";
}
