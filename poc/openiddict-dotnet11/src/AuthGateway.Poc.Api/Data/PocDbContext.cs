using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;

namespace AuthGateway.Poc.Api.Data;

public sealed class PocDbContext(DbContextOptions<PocDbContext> options)
    : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<PocOpSessionRecord> OpSessions => Set<PocOpSessionRecord>();

    public DbSet<PocOpClientSessionRecord> OpClientSessions => Set<PocOpClientSessionRecord>();

    public DbSet<PocBackchannelLogoutOutboxRecord> BackchannelLogoutOutbox =>
        Set<PocBackchannelLogoutOutboxRecord>();

    public DbSet<DataProtectionKey> DataProtectionKeys { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<PocOpSessionRecord>(entity =>
        {
            entity.ToTable("poc_op_sessions");
            entity.HasKey(session => session.SessionId);
            entity.Property(session => session.SessionId).HasMaxLength(64);
            entity.Property(session => session.Subject).HasMaxLength(500).IsRequired();
            entity.HasIndex(session => session.Subject);
        });

        modelBuilder.Entity<PocOpClientSessionRecord>(entity =>
        {
            entity.ToTable("poc_op_client_sessions");
            entity.HasKey(session => new { session.SessionId, session.ClientId });
            entity.Property(session => session.SessionId).HasMaxLength(64);
            entity.Property(session => session.ClientId).HasMaxLength(200);
            entity.Property(session => session.BackchannelLogoutUri).HasMaxLength(1000);
            entity.Property(session => session.Subject).HasMaxLength(500).IsRequired();
            entity.HasIndex(session => new { session.ClientId, session.Subject });
        });

        modelBuilder.Entity<DataProtectionKey>(entity =>
        {
            entity.ToTable("poc_data_protection_keys");
        });

        modelBuilder.Entity<PocBackchannelLogoutOutboxRecord>(entity =>
        {
            entity.ToTable("poc_backchannel_logout_outbox");
            entity.HasKey(record => record.Id);
            entity.Property(record => record.ClientId).HasMaxLength(200).IsRequired();
            entity.Property(record => record.SessionId).HasMaxLength(64).IsRequired();
            entity.Property(record => record.Endpoint).HasMaxLength(1000).IsRequired();
            entity.Property(record => record.LogoutToken).IsRequired();
            entity.Property(record => record.TokenId).HasMaxLength(200).IsRequired();
            entity.Property(record => record.Status).HasMaxLength(40).IsRequired();
            entity.Property(record => record.LastError).HasMaxLength(200);
            entity.HasIndex(record => new { record.Status, record.NextAttemptAt });
            entity.HasIndex(record => record.ExpiresAt);
            entity.HasIndex(record => new { record.SessionId, record.ClientId }).IsUnique();
        });
    }
}
