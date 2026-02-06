using Microsoft.EntityFrameworkCore;

namespace Kokenz.Offline;

public sealed class OfflineDbContext(DbContextOptions<OfflineDbContext> options) : DbContext(options)
{
    public DbSet<OfflineProfileEntity> Profiles => Set<OfflineProfileEntity>();
    public DbSet<OfflineActiveProfileEntity> ActiveProfiles => Set<OfflineActiveProfileEntity>();
    public DbSet<OfflineCommandEntity> Commands => Set<OfflineCommandEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OfflineProfileEntity>(entity =>
        {
            entity.HasKey(profile => profile.Id);
            entity.Property(profile => profile.Name).HasMaxLength(80);
            entity.Property(profile => profile.Type).HasMaxLength(16);
        });

        modelBuilder.Entity<OfflineActiveProfileEntity>(entity =>
        {
            entity.HasKey(active => active.Key);
            entity.Property(active => active.Key).HasMaxLength(32);
        });

        modelBuilder.Entity<OfflineCommandEntity>(entity =>
        {
            entity.HasKey(command => command.Id);
            entity.Property(command => command.Type).HasMaxLength(120);
        });
    }
}

public sealed class OfflineProfileEntity
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool RequiresPin { get; set; }
    public bool IsPinLocked { get; set; }
    public int SyncStatus { get; set; }
    public DateTimeOffset LastModifiedOn { get; set; }
}

public sealed class OfflineActiveProfileEntity
{
    public string Key { get; set; } = "current";
    public Guid? ProfileId { get; set; }
    public DateTimeOffset SelectedOn { get; set; }
}

public sealed class OfflineCommandEntity
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public int Status { get; set; }
    public int AttemptCount { get; set; }
    public DateTimeOffset CreatedOn { get; set; }
    public DateTimeOffset? LastAttemptOn { get; set; }
    public string? LastError { get; set; }
}
