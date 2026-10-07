using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VehicleCare.Domain.Entities;

namespace VehicleCare.Infrastructure.Persistence;

public sealed class IdentityAccount : IdentityUser<Guid>;

public sealed class RefreshSession
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string TokenHash { get; set; } = "";
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
}

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<IdentityAccount, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<User> Profiles => Set<User>();
    public DbSet<Vehicle> Vehicles => Set<Vehicle>();
    public DbSet<VehicleMileage> Mileages => Set<VehicleMileage>();
    public DbSet<RefreshSession> RefreshSessions => Set<RefreshSession>();
    public DbSet<MaintenanceType> MaintenanceTypes => Set<MaintenanceType>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();
    public DbSet<MaintenanceSchedule> MaintenanceSchedules => Set<MaintenanceSchedule>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<VehicleCatalogImage> VehicleCatalogImages => Set<VehicleCatalogImage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<IdentityAccount>().HasIndex(x => x.NormalizedEmail).IsUnique();
        builder.Entity<User>(b =>
        {
            b.HasKey(x => x.Id);
            b.Property(x => x.TimeZone).HasMaxLength(100);
            b.Property(x => x.Currency).HasMaxLength(3);
            b.HasOne<IdentityAccount>().WithOne().HasForeignKey<User>(x => x.Id).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<Vehicle>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.OwnerId, x.CreatedAt });
            b.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Cascade);
            b.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.FuelType).HasConversion<string>().HasMaxLength(20);
            b.Property(x => x.Brand).HasMaxLength(80);
            b.Property(x => x.Model).HasMaxLength(100);
            b.Property(x => x.Engine).HasMaxLength(80);
            b.Property(x => x.Plate).HasMaxLength(20);
            b.Property(x => x.Nickname).HasMaxLength(80);
            b.Property(x => x.PhotoKey).HasMaxLength(300);
            b.HasMany(x => x.MileageReadings).WithOne().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.MaintenanceRecords).WithOne().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.MaintenanceSchedules).WithOne().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Cascade);
            b.ToTable(t => t.HasCheckConstraint("CK_Vehicle_Year", "\"Year\" IS NULL OR \"Year\" >= 1886"));
        });
        builder.Entity<VehicleCatalogImage>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.NormalizedKey).IsUnique();
            b.HasIndex(x => new { x.Make, x.Model, x.Year, x.Trim, x.Color });
            b.Property(x => x.NormalizedKey).HasMaxLength(350);
            b.Property(x => x.Make).HasMaxLength(80);
            b.Property(x => x.Model).HasMaxLength(100);
            b.Property(x => x.Trim).HasMaxLength(80);
            b.Property(x => x.Color).HasMaxLength(50);
            b.Property(x => x.ImageUrl).HasMaxLength(1000);
            b.Property(x => x.Provider).HasMaxLength(50);
            b.Property(x => x.ProviderReference).HasMaxLength(200);
            b.ToTable(t => t.HasCheckConstraint("CK_VehicleCatalogImage_Year", "\"Year\" >= 1886"));
        });
        builder.Entity<MaintenanceType>(b =>
        {
            b.HasKey(x => x.Id); b.HasIndex(x => x.Code).IsUnique();
            b.Property(x => x.Code).HasMaxLength(50); b.Property(x => x.Name).HasMaxLength(100); b.Property(x => x.Symbol).HasMaxLength(80);
            b.HasData(MaintenanceCatalog.All);
        });
        builder.Entity<MaintenanceRecord>(b =>
        {
            b.HasKey(x => x.Id); b.HasIndex(x => new { x.VehicleId, x.PerformedOn });
            b.HasOne<MaintenanceType>().WithMany().HasForeignKey(x => x.MaintenanceTypeId).OnDelete(DeleteBehavior.Restrict);
            b.Property(x => x.Workshop).HasMaxLength(160); b.Property(x => x.Notes).HasMaxLength(2000);
            b.Property(x => x.OilType).HasMaxLength(80); b.Property(x => x.OilBrand).HasMaxLength(80);
            b.HasOne(x => x.Expense).WithOne().HasForeignKey<Expense>(x => x.MaintenanceRecordId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Documents).WithOne().HasForeignKey(x => x.MaintenanceRecordId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<MaintenanceSchedule>(b =>
        {
            b.HasKey(x => x.Id); b.HasIndex(x => new { x.VehicleId, x.MaintenanceTypeId }).IsUnique();
            b.HasOne<MaintenanceType>().WithMany().HasForeignKey(x => x.MaintenanceTypeId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<MaintenanceRecord>().WithMany().HasForeignKey(x => x.SourceRecordId).OnDelete(DeleteBehavior.SetNull);
            b.ToTable(t => t.HasCheckConstraint("CK_Schedule_Interval", "\"IntervalMileage\" IS NOT NULL OR \"IntervalMonths\" IS NOT NULL"));
        });
        builder.Entity<Expense>(b =>
        {
            b.HasKey(x => x.Id); b.HasIndex(x => x.MaintenanceRecordId).IsUnique();
            b.Property(x => x.Amount).HasPrecision(18, 2); b.Property(x => x.Currency).HasMaxLength(3);
            b.ToTable(t => t.HasCheckConstraint("CK_Expense_Nonnegative", "\"Amount\" >= 0"));
        });
        builder.Entity<Document>(b =>
        {
            b.HasKey(x => x.Id); b.HasIndex(x => x.VehicleId); b.Property(x => x.StorageKey).HasMaxLength(300);
            b.Property(x => x.FileName).HasMaxLength(255); b.Property(x => x.ContentType).HasMaxLength(100);
            b.HasOne<Vehicle>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<VehicleMileage>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => new { x.VehicleId, x.RecordedAt });
            b.ToTable(t => t.HasCheckConstraint("CK_Mileage_Nonnegative", "\"Mileage\" >= 0"));
        });
        builder.Entity<RefreshSession>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.TokenHash).IsUnique();
            b.Property(x => x.TokenHash).HasMaxLength(64);
            b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
