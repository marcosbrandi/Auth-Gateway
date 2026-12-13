using AuthGateway.Domain;
using Microsoft.EntityFrameworkCore;

namespace AuthGateway.Infrastructure;

public sealed class AuthGatewayDbContext(DbContextOptions<AuthGatewayDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Provider> Providers => Set<Provider>();
    public DbSet<ExternalIdentity> ExternalIdentities => Set<ExternalIdentity>();
    public DbSet<ExternalIdentityLinkEvent> ExternalIdentityLinkEvents => Set<ExternalIdentityLinkEvent>();
    public DbSet<OidcClient> OidcClients => Set<OidcClient>();
    public DbSet<ClientRedirectUri> ClientRedirectUris => Set<ClientRedirectUri>();
    public DbSet<ClientProviderPolicy> ClientProviderPolicies => Set<ClientProviderPolicy>();
    public DbSet<ClientAssignment> ClientAssignments => Set<ClientAssignment>();
    public DbSet<UserConsent> UserConsents => Set<UserConsent>();
    public DbSet<UserConsentEvent> UserConsentEvents => Set<UserConsentEvent>();
    public DbSet<OpSession> OpSessions => Set<OpSession>();
    public DbSet<AuthenticationEvent> AuthenticationEvents => Set<AuthenticationEvent>();
    public DbSet<AuthenticationEventDependency> AuthenticationEventDependencies => Set<AuthenticationEventDependency>();
    public DbSet<AuthorizationTransaction> AuthorizationTransactions => Set<AuthorizationTransaction>();
    public DbSet<ClientGrant> ClientGrants => Set<ClientGrant>();
    public DbSet<RefreshTokenFamily> RefreshTokenFamilies => Set<RefreshTokenFamily>();
    public DbSet<RefreshTokenRecord> RefreshTokenRecords => Set<RefreshTokenRecord>();
    public DbSet<RevocationEvent> RevocationEvents => Set<RevocationEvent>();
    public DbSet<LogoutDelivery> LogoutDeliveries => Set<LogoutDelivery>();
    public DbSet<LogoutDeliveryAttempt> LogoutDeliveryAttempts => Set<LogoutDeliveryAttempt>();
    public DbSet<SecurityAuditEvent> SecurityAuditEvents => Set<SecurityAuditEvent>();
    public DbSet<SecurityOutboxEvent> SecurityOutboxEvents => Set<SecurityOutboxEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.UseOpenIddict();

        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(e => e.ClrType.Namespace == typeof(Account).Namespace))
        {
            var table = ToSnakeCase(entityType.ClrType.Name);
            table = table.EndsWith("y", StringComparison.Ordinal) ? table[..^1] + "ies" : table + "s";
            modelBuilder.Entity(entityType.ClrType).ToTable(table);
        }

        modelBuilder.Entity<Account>().HasIndex(e => e.Subject).IsUnique();
        modelBuilder.Entity<Provider>().HasIndex(e => e.ProviderKey).IsUnique();
        modelBuilder.Entity<ExternalIdentity>().HasIndex(e => new { e.IssuerNamespace, e.ExactSubject }).IsUnique();
        modelBuilder.Entity<OidcClient>().HasIndex(e => e.ClientId).IsUnique();
        modelBuilder.Entity<ClientRedirectUri>().HasIndex(e => new { e.OidcClientId, e.Kind, e.ExactUri }).IsUnique();
        modelBuilder.Entity<ClientProviderPolicy>().HasIndex(e => new { e.OidcClientId, e.ProviderId }).IsUnique();
        modelBuilder.Entity<ClientAssignment>().HasIndex(e => new { e.AccountId, e.OidcClientId }).IsUnique();
        modelBuilder.Entity<OpSession>().HasIndex(e => e.SessionId).IsUnique();
        modelBuilder.Entity<ClientGrant>().HasIndex(e => new { e.AccountId, e.OidcClientId }).IsUnique();
        modelBuilder.Entity<RefreshTokenRecord>().HasIndex(e => e.KeyedHash).IsUnique();
        modelBuilder.Entity<LogoutDelivery>().HasIndex(e => new { e.RevocationEventId, e.OidcClientId, e.TargetSessionId, e.TargetSubject }).IsUnique();

        foreach (var relationship in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            relationship.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }

    private static string ToSnakeCase(string value) =>
        string.Concat(value.Select((c, i) => i > 0 && char.IsUpper(c) ? "_" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));
}
