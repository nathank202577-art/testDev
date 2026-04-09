using PetFoodPricing.Shared.Models;

namespace PetFoodPricing.Server.Services;

/// <summary>
/// Abstraction over the enterprise data lake integration that provides read-only
/// access to customer and formula records sourced from C5 (ERP) and Plex (MES).
/// </summary>
/// <remarks>
/// In production this interface would be backed by an implementation that authenticates
/// against Azure Data Lake Storage Gen2 (or Azure Synapse / Databricks) and executes
/// parameterised queries against the curated / gold layer tables that expose
/// customer master data and bill-of-materials / formula records.
/// The stub implementation below returns mock data suitable for local development
/// and integration test bootstrapping.
/// </remarks>
public interface IDataLakeService
{
    /// <summary>
    /// Retrieves all customers available in the data lake.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Sequence of <see cref="Customer"/> objects populated from the data lake.</returns>
    Task<IReadOnlyList<Customer>> GetCustomersAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a single customer by their external system identifier.
    /// </summary>
    /// <param name="externalId">The C5 or Plex customer number.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The matching <see cref="Customer"/>, or <c>null</c> if not found.</returns>
    Task<Customer?> GetCustomerByExternalIdAsync(string externalId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves all formula / BOM records available in the data lake.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Sequence of <see cref="Formula"/> objects populated from the data lake.</returns>
    Task<IReadOnlyList<Formula>> GetFormulasAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Retrieves a single formula by its external system identifier.
    /// </summary>
    /// <param name="externalId">The Plex BOM / formula number.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The matching <see cref="Formula"/>, or <c>null</c> if not found.</returns>
    Task<Formula?> GetFormulaByExternalIdAsync(string externalId, CancellationToken cancellationToken = default);
}

/// <summary>
/// Stub implementation of <see cref="IDataLakeService"/> that returns static mock data.
/// </summary>
/// <remarks>
/// Replace this class with a real implementation that:
/// <list type="number">
///   <item>Authenticates using <c>DefaultAzureCredential</c> (Managed Identity in production).</item>
///   <item>Connects to Azure Data Lake Storage Gen2 or Azure Synapse Analytics.</item>
///   <item>Executes SQL or Spark queries against the gold-layer tables:
///     <c>gold.dim_customer</c> and <c>gold.dim_formula_bom</c>.</item>
///   <item>Maps query results to the shared model types.</item>
/// </list>
/// </remarks>
public class DataLakeService : IDataLakeService
{
    private readonly ILogger<DataLakeService> _logger;

    // ── Static mock data ──────────────────────────────────────────────────────

    private static readonly List<Customer> MockCustomers =
    [
        new Customer
        {
            Id           = 0, // Not persisted — sourced from data lake
            ExternalId   = "C5-10001",
            Name         = "Paws & Whiskers Pet Foods",
            ContactName  = "Sandra Meyers",
            ContactEmail = "smeyers@pawsandwhiskers.com",
            ContactPhone = "555-0101",
            Address      = "1234 Kibble Lane",
            City         = "Austin",
            State        = "TX",
            Zip          = "78701",
            IsActive     = true,
            SourceSystem = "C5",
            CreatedAt    = new DateTime(2023, 3, 15, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt    = new DateTime(2024, 11, 1, 0, 0, 0, DateTimeKind.Utc),
        },
        new Customer
        {
            Id           = 0,
            ExternalId   = "C5-10002",
            Name         = "Golden Retriever Nutrition Co.",
            ContactName  = "Tom Briggs",
            ContactEmail = "tom.briggs@grnutrition.com",
            ContactPhone = "555-0202",
            Address      = "9 Biscuit Blvd",
            City         = "Denver",
            State        = "CO",
            Zip          = "80201",
            IsActive     = true,
            SourceSystem = "C5",
            CreatedAt    = new DateTime(2022, 7, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt    = new DateTime(2024, 9, 14, 0, 0, 0, DateTimeKind.Utc),
        },
        new Customer
        {
            Id           = 0,
            ExternalId   = "PLX-20001",
            Name         = "Feline Gourmet Brands",
            ContactName  = "Alicia Novak",
            ContactEmail = "anovak@felinegourmet.com",
            ContactPhone = "555-0303",
            Address      = "42 Tuna Court",
            City         = "Portland",
            State        = "OR",
            Zip          = "97201",
            IsActive     = true,
            SourceSystem = "Plex",
            CreatedAt    = new DateTime(2024, 1, 20, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt    = new DateTime(2024, 12, 5, 0, 0, 0, DateTimeKind.Utc),
        },
    ];

    private static readonly List<Formula> MockFormulas =
    [
        new Formula
        {
            Id                   = 0,
            ExternalId           = "BOM-5001",
            Name                 = "Adult Chicken & Brown Rice",
            Description          = "High-protein adult dog formula with cage-free chicken and whole-grain brown rice.",
            IngredientCostPerLb  = 0.68m,
            YieldFactor          = 0.92m,
            IsActive             = true,
            SourceSystem         = "Plex",
            CreatedAt            = new DateTime(2023, 1, 10, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt            = new DateTime(2024, 8, 3, 0, 0, 0, DateTimeKind.Utc),
        },
        new Formula
        {
            Id                   = 0,
            ExternalId           = "BOM-5002",
            Name                 = "Grain-Free Salmon & Sweet Potato",
            Description          = "Limited-ingredient diet with wild-caught salmon for sensitive dogs.",
            IngredientCostPerLb  = 1.15m,
            YieldFactor          = 0.90m,
            IsActive             = true,
            SourceSystem         = "Plex",
            CreatedAt            = new DateTime(2023, 5, 22, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt            = new DateTime(2024, 10, 18, 0, 0, 0, DateTimeKind.Utc),
        },
        new Formula
        {
            Id                   = 0,
            ExternalId           = "BOM-5003",
            Name                 = "Indoor Cat Chicken & Pea",
            Description          = "Low-calorie indoor cat formula with L-carnitine for weight management.",
            IngredientCostPerLb  = 0.82m,
            YieldFactor          = 0.91m,
            IsActive             = true,
            SourceSystem         = "Plex",
            CreatedAt            = new DateTime(2023, 9, 1, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt            = new DateTime(2024, 11, 30, 0, 0, 0, DateTimeKind.Utc),
        },
        new Formula
        {
            Id                   = 0,
            ExternalId           = "BOM-5004",
            Name                 = "Puppy Lamb & Oatmeal",
            Description          = "Highly digestible puppy formula with DHA from fish oil for brain development.",
            IngredientCostPerLb  = 0.95m,
            YieldFactor          = 0.93m,
            IsActive             = true,
            SourceSystem         = "Plex",
            CreatedAt            = new DateTime(2024, 2, 14, 0, 0, 0, DateTimeKind.Utc),
            UpdatedAt            = new DateTime(2024, 12, 1, 0, 0, 0, DateTimeKind.Utc),
        },
    ];

    /// <summary>
    /// Initializes a new instance of <see cref="DataLakeService"/>.
    /// </summary>
    public DataLakeService(ILogger<DataLakeService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Customer>> GetCustomersAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "[DataLakeService STUB] Returning {Count} mock customers. " +
            "Replace with real data lake query against gold.dim_customer.",
            MockCustomers.Count);

        // Return a read-only view of the static mock list
        IReadOnlyList<Customer> result = MockCustomers.AsReadOnly();

        return Task.FromResult(result);
    }

    /// <inheritdoc />
    public Task<Customer?> GetCustomerByExternalIdAsync(
        string externalId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "[DataLakeService STUB] Looking up customer ExternalId={ExternalId}.",
            externalId);

        Customer? match = MockCustomers.FirstOrDefault(
            c => string.Equals(c.ExternalId, externalId, StringComparison.OrdinalIgnoreCase));

        return Task.FromResult(match);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Formula>> GetFormulasAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "[DataLakeService STUB] Returning {Count} mock formulas. " +
            "Replace with real data lake query against gold.dim_formula_bom.",
            MockFormulas.Count);

        IReadOnlyList<Formula> result = MockFormulas.AsReadOnly();

        return Task.FromResult(result);
    }

    /// <inheritdoc />
    public Task<Formula?> GetFormulaByExternalIdAsync(
        string externalId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "[DataLakeService STUB] Looking up formula ExternalId={ExternalId}.",
            externalId);

        Formula? match = MockFormulas.FirstOrDefault(
            f => string.Equals(f.ExternalId, externalId, StringComparison.OrdinalIgnoreCase));

        return Task.FromResult(match);
    }
}
