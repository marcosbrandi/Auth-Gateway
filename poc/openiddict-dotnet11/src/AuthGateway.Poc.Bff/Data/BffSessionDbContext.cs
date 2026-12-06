using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AuthGateway.Poc.Bff.Data;

public sealed class BffSessionDbContext(DbContextOptions<BffSessionDbContext> options)
    : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<BffSessionRecord> Sessions => Set<BffSessionRecord>();

    public DbSet<BffRefreshAttempt> RefreshAttempts => Set<BffRefreshAttempt>();

    public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<BffSessionRecord>(entity =>
        {
            entity.ToTable("bff_sessions");
            entity.HasKey(session => session.SessionHandleHash);
            entity.Property(session => session.SessionHandleHash).HasMaxLength(64);
            entity.Property(session => session.ClientId).HasMaxLength(200).IsRequired();
            entity.Property(session => session.Issuer).HasMaxLength(500).IsRequired();
            entity.Property(session => session.Subject).HasMaxLength(500).IsRequired();
            entity.Property(session => session.ProviderSessionId).HasMaxLength(200);
            entity.HasIndex(session => new { session.Issuer, session.ClientId, session.ProviderSessionId });
            entity.Property(session => session.ProtectedTicket).IsRequired();
            entity.Property(session => session.RevocationReason).HasMaxLength(200);
            entity.Property(session => session.ConcurrencyVersion).IsConcurrencyToken();
            entity.HasIndex(session => new { session.ClientId, session.Subject });
            entity.HasIndex(session => session.IdleExpiresAt);
            entity.HasIndex(session => session.AbsoluteExpiresAt);
        });

        modelBuilder.Entity<BffRefreshAttempt>(entity =>
        {
            entity.ToTable("bff_refresh_attempts");
            entity.HasKey(attempt => attempt.SessionHandleHash);
            entity.Property(attempt => attempt.SessionHandleHash).HasColumnName("session_handle_hash").HasMaxLength(64);
            entity.Property(attempt => attempt.State).HasColumnName("state").HasMaxLength(40).IsRequired();
            entity.Property(attempt => attempt.Generation).HasColumnName("generation").IsConcurrencyToken();
            entity.Property(attempt => attempt.LeaseId).HasColumnName("lease_id");
            entity.Property(attempt => attempt.LeaseExpiresAt).HasColumnName("lease_expires_at");
            entity.Property(attempt => attempt.DispatchStartedAt).HasColumnName("dispatch_started_at");
            entity.Property(attempt => attempt.UpdatedAt).HasColumnName("updated_at");
            entity.Property(attempt => attempt.FailureCode).HasColumnName("failure_code").HasMaxLength(100);
            entity.HasIndex(attempt => attempt.LeaseExpiresAt);
        });

        modelBuilder.Entity<DataProtectionKey>(entity =>
        {
            entity.ToTable("bff_data_protection_keys");
        });
    }
}
