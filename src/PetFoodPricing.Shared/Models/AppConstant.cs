using System.ComponentModel.DataAnnotations;

namespace PetFoodPricing.Shared.Models;

/// <summary>
/// System-wide configuration constants managed by administrators.
/// Well-known keys include:
/// <list type="bullet">
///   <item><term>IngredientMarkup</term><description>Default ingredient markup percentage (e.g. "15").</description></item>
///   <item><term>ProductionConversionCostPerLb</term><description>Default production conversion cost per pound (e.g. "0.25").</description></item>
///   <item><term>DefaultYieldFactor</term><description>Default yield factor applied when a formula does not specify one (e.g. "0.92").</description></item>
/// </list>
/// </summary>
public class AppConstant
{
    /// <summary>Internal surrogate primary key.</summary>
    public int Id { get; set; }

    /// <summary>
    /// Unique key used to look up the constant (e.g. "IngredientMarkup").
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// String-encoded value for the constant.
    /// Callers are responsible for parsing to the appropriate CLR type.
    /// </summary>
    [Required]
    [MaxLength(500)]
    public string Value { get; set; } = string.Empty;

    /// <summary>Human-readable explanation of what this constant controls.</summary>
    [MaxLength(1000)]
    public string? Description { get; set; }

    /// <summary>Logical grouping for display purposes (e.g. "Pricing", "System").</summary>
    [Required]
    [MaxLength(100)]
    public string Category { get; set; } = string.Empty;

    /// <summary>Whether this constant is currently in use.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>UTC timestamp when the record was last modified.</summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Identity of the user who last changed this constant.</summary>
    [MaxLength(200)]
    public string UpdatedBy { get; set; } = string.Empty;
}
