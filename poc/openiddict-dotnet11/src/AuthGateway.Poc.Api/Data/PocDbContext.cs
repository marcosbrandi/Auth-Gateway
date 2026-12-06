using Microsoft.EntityFrameworkCore;

namespace AuthGateway.Poc.Api.Data;

public sealed class PocDbContext(DbContextOptions<PocDbContext> options)
    : DbContext(options)
{
    public DbSet<PocOpSessionRecord> OpSessions => Set<PocOpSessionRecord>();

    public DbSet<PocOpClientSessionRecord> OpClientSessions => Set<PocOpClientSessionRecord>();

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
            entity.Property(session => session.Subject).HasMaxLength(500).IsRequired();
            entity.HasIndex(session => new { session.ClientId, session.Subject });
        });
    }
}
