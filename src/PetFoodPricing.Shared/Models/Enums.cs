namespace PetFoodPricing.Shared.Models;

/// <summary>
/// Distinguishes whether a pricing record represents a customer-facing quote
/// or an internal cost calculation.
/// </summary>
public enum PricingRecordType
{
    /// <summary>A customer-facing price quote.</summary>
    Quote,

    /// <summary>An internal cost/margin analysis record.</summary>
    Cost
}

/// <summary>
/// Lifecycle status of a pricing record.
/// </summary>
public enum PricingRecordStatus
{
    /// <summary>Record is in progress and not yet visible to downstream consumers.</summary>
    Draft,

    /// <summary>Record has been approved and is the authoritative pricing for its effective date.</summary>
    Published
}

/// <summary>
/// Supported file formats for pricing record export.
/// </summary>
public enum ExportFormat
{
    /// <summary>Portable Document Format.</summary>
    Pdf,

    /// <summary>Microsoft Excel workbook.</summary>
    Xlsx,

    /// <summary>Comma-separated values text file.</summary>
    Csv
}
