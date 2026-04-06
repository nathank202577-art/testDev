using Microsoft.EntityFrameworkCore;
using PetFoodPricing.Shared.Models;

namespace PetFoodPricing.Server.Data;

/// <summary>
/// Entity Framework Core database context for the Pet Food Pricing application.
/// Manages all domain entities and enforces key uniqueness / indexing constraints.
/// </summary>
public class AppDbContext : DbContext
{
    /// <inheritdoc />
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // ---- DbSets ----

    /// <summary>Customer records sourced from C5 / Plex.</summary>
    public DbSet<Customer> Customers => Set<Customer>();

    /// <summary>Formula (diet recipe) definitions.</summary>
    public DbSet<Formula> Formulas => Set<Formula>();

    /// <summary>Package format (bag size) configurations.</summary>
    public DbSet<PackageFormat> PackageFormats => Set<PackageFormat>();

    /// <summary>SKUs linking formulas and package formats per customer.</summary>
    public DbSet<SKU> SKUs => Set<SKU>();

    /// <summary>Pricing record snapshots (quotes and cost records).</summary>
    public DbSet<PricingRecord> PricingRecords => Set<PricingRecord>();

    /// <summary>Volume discount tiers attached to pricing records.</summary>
    public DbSet<VolumeDiscountTier> VolumeDiscountTiers => Set<VolumeDiscountTier>();

    /// <summary>System-wide configuration constants managed by administrators.</summary>
    public DbSet<AppConstant> AppConstants => Set<AppConstant>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ── Customer ──────────────────────────────────────────────────────────
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(c => c.Id);

            entity.HasIndex(c => c.ExternalId)
                  .HasDatabaseName("IX_Customer_ExternalId");

            entity.Property(c => c.SourceSystem).HasDefaultValue("C5");

            entity.HasMany(c => c.Formulas)
                  .WithOne(f => f.Customer)
                  .HasForeignKey(f => f.CustomerId)
                  .IsRequired(false)
                  .OnDelete(DeleteBehavior.SetNull);

            entity.HasMany(c => c.SKUs)
                  .WithOne(s => s.Customer)
                  .HasForeignKey(s => s.CustomerId)
                  .IsRequired(false)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // ── Formula ───────────────────────────────────────────────────────────
        modelBuilder.Entity<Formula>(entity =>
        {
            entity.HasKey(f => f.Id);

            entity.HasIndex(f => f.ExternalId)
                  .HasDatabaseName("IX_Formula_ExternalId");

            entity.Property(f => f.YieldFactor).HasDefaultValue(0.92m);
            entity.Property(f => f.IngredientCostPerLb).HasColumnType("decimal(18,6)");
            entity.Property(f => f.YieldFactor).HasColumnType("decimal(10,6)");

            entity.HasMany(f => f.SKUs)
                  .WithOne(s => s.Formula)
                  .HasForeignKey(s => s.FormulaId)
                  .IsRequired()
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(f => f.PricingRecords)
                  .WithOne(pr => pr.Formula)
                  .HasForeignKey(pr => pr.FormulaId)
                  .IsRequired()
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ── PackageFormat ─────────────────────────────────────────────────────
        modelBuilder.Entity<PackageFormat>(entity =>
        {
            entity.HasKey(pf => pf.Id);
            entity.Property(pf => pf.BagSizeLbs).HasColumnType("decimal(10,4)");
            entity.Property(pf => pf.PackConversionCostPerLb).HasColumnType("decimal(18,6)");
        });

        // ── SKU ───────────────────────────────────────────────────────────────
        modelBuilder.Entity<SKU>(entity =>
        {
            entity.HasKey(s => s.Id);

            // Unique: one SKU per formula + package format + customer (null treated as generic)
            entity.HasIndex(s => new { s.FormulaId, s.PackageFormatId, s.CustomerId })
                  .IsUnique()
                  .HasDatabaseName("UX_SKU_Formula_PackageFormat_Customer");

            entity.HasOne(s => s.PackageFormat)
                  .WithMany()
                  .HasForeignKey(s => s.PackageFormatId)
                  .IsRequired()
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(s => s.PricingRecords)
                  .WithOne(pr => pr.SKU)
                  .HasForeignKey(pr => pr.SKUId)
                  .IsRequired(false)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // ── PricingRecord ─────────────────────────────────────────────────────
        modelBuilder.Entity<PricingRecord>(entity =>
        {
            entity.HasKey(pr => pr.Id);

            entity.Property(pr => pr.IngredientCostPerLb).HasColumnType("decimal(18,6)");
            entity.Property(pr => pr.IngredientMarkupPct).HasColumnType("decimal(10,4)");
            entity.Property(pr => pr.ProductionConversionCostPerLb).HasColumnType("decimal(18,6)");
            entity.Property(pr => pr.PackConversionCostPerLb).HasColumnType("decimal(18,6)");
            entity.Property(pr => pr.YieldFactor).HasColumnType("decimal(10,6)");
            entity.Property(pr => pr.BagSizeLbs).HasColumnType("decimal(10,4)");
            entity.Property(pr => pr.RunRatePerDay).HasColumnType("decimal(18,4)");
            entity.Property(pr => pr.TotalCostPerLb).HasColumnType("decimal(18,6)");
            entity.Property(pr => pr.PricePerBag).HasColumnType("decimal(18,4)");
            entity.Property(pr => pr.PricePerBundle).HasColumnType("decimal(18,4)");
            entity.Property(pr => pr.VolumeDiscountPct).HasColumnType("decimal(10,4)");
            entity.Property(pr => pr.FinalPricePerBundle).HasColumnType("decimal(18,4)");

            entity.HasMany(pr => pr.VolumeDiscountTiers)
                  .WithOne(vdt => vdt.PricingRecord)
                  .HasForeignKey(vdt => vdt.PricingRecordId)
                  .IsRequired()
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(pr => pr.Customer)
                  .WithMany()
                  .HasForeignKey(pr => pr.CustomerId)
                  .IsRequired(false)
                  .OnDelete(DeleteBehavior.SetNull);
        });

        // ── VolumeDiscountTier ────────────────────────────────────────────────
        modelBuilder.Entity<VolumeDiscountTier>(entity =>
        {
            entity.HasKey(vdt => vdt.Id);
            entity.Property(vdt => vdt.DiscountPct).HasColumnType("decimal(10,4)");
        });

        // ── AppConstant ───────────────────────────────────────────────────────
        modelBuilder.Entity<AppConstant>(entity =>
        {
            entity.HasKey(ac => ac.Id);

            entity.HasIndex(ac => ac.Key)
                  .IsUnique()
                  .HasDatabaseName("UX_AppConstant_Key");
        });

        // ── Seed data ─────────────────────────────────────────────────────────
        SeedAppConstants(modelBuilder);
    }

    private static void SeedAppConstants(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppConstant>().HasData(
            new AppConstant
            {
                Id          = 1,
                Key         = "IngredientMarkup",
                Value       = "15",
                Description = "Default ingredient markup percentage applied to raw ingredient cost (e.g. 15 = 15%).",
                Category    = "Pricing",
                IsActive    = true,
                UpdatedAt   = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedBy   = "system"
            },
            new AppConstant
            {
                Id          = 2,
                Key         = "ProductionConversionCostPerLb",
                Value       = "0.25",
                Description = "Default production / processing conversion cost added per pound of finished product.",
                Category    = "Pricing",
                IsActive    = true,
                UpdatedAt   = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedBy   = "system"
            },
            new AppConstant
            {
                Id          = 3,
                Key         = "DefaultYieldFactor",
                Value       = "0.92",
                Description = "Default yield factor (finished weight ÷ raw ingredient weight) used when a formula has no override.",
                Category    = "Pricing",
                IsActive    = true,
                UpdatedAt   = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedBy   = "system"
            }
        );
    }
}
