using System.ComponentModel.DataAnnotations;

namespace PetFoodPricing.Shared.Models;

/// <summary>
/// Represents a pet food customer whose formulas and SKUs are managed in the pricing system.
/// Customers are sourced from C5 or Plex via the data lake integration.
/// </summary>
public class Customer
{
    /// <summary>Internal surrogate primary key.</summary>
    public int Id { get; set; }

    /// <summary>
    /// External identifier from the source system (C5 or Plex customer number).
    /// Used to correlate with data lake records.
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string ExternalId { get; set; } = string.Empty;

    /// <summary>Legal or trading name of the customer.</summary>
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Primary point-of-contact name at the customer's organisation.</summary>
    [MaxLength(150)]
    public string ContactName { get; set; } = string.Empty;

    /// <summary>Contact email address.</summary>
    [MaxLength(254)]
    [EmailAddress]
    public string ContactEmail { get; set; } = string.Empty;

    /// <summary>Contact phone number.</summary>
    [MaxLength(30)]
    public string ContactPhone { get; set; } = string.Empty;

    /// <summary>Street address line.</summary>
    [MaxLength(250)]
    public string Address { get; set; } = string.Empty;

    /// <summary>City.</summary>
    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    /// <summary>State or province code.</summary>
    [MaxLength(50)]
    public string State { get; set; } = string.Empty;

    /// <summary>Postal / ZIP code.</summary>
    [MaxLength(20)]
    public string Zip { get; set; } = string.Empty;

    /// <summary>Free-form internal notes about the customer.</summary>
    public string? Notes { get; set; }

    /// <summary>URL to the customer's logo stored in Azure Blob Storage.</summary>
    [MaxLength(2048)]
    public string? LogoUrl { get; set; }

    /// <summary>Whether this customer is currently active in the pricing system.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>UTC timestamp when the record was first created.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>UTC timestamp when the record was last modified.</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Source system that owns this customer record (e.g. "C5", "Plex").
    /// Defaults to "C5".
    /// </summary>
    [MaxLength(50)]
    public string SourceSystem { get; set; } = "C5";

    // ---- Navigation properties ----

    /// <summary>All formulas (diets) associated with this customer.</summary>
    public ICollection<Formula> Formulas { get; set; } = [];

    /// <summary>All SKUs associated with this customer.</summary>
    public ICollection<SKU> SKUs { get; set; } = [];
}
