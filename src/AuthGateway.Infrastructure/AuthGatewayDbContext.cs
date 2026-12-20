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
    public DbSet<TokenSessionAssociation> TokenSessionAssociations => Set<TokenSessionAssociation>();
    public DbSet<RefreshTokenRecord> RefreshTokenRecords => Set<RefreshTokenRecord>();
    public DbSet<RevocationEvent> RevocationEvents => Set<RevocationEvent>();
    public DbSet<LogoutDelivery> LogoutDeliveries => Set<LogoutDelivery>();
    public DbSet<LogoutDeliveryAttempt> LogoutDeliveryAttempts => Set<LogoutDeliveryAttempt>();
    public DbSet<SecurityAuditEvent> SecurityAuditEvents => Set<SecurityAuditEvent>();
    public DbSet<SecurityOutboxEvent> SecurityOutboxEvents => Set<SecurityOutboxEvent>();
    public DbSet<AdministratorBootstrap> AdministratorBootstraps => Set<AdministratorBootstrap>();

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        TouchEntities();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        TouchEntities();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void TouchEntities()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var entry in ChangeTracker.Entries<Entity>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.UseOpenIddict();

        foreach (var entityType in modelBuilder.Model.GetEntityTypes()
                     .Where(e => e.ClrType.Namespace == typeof(Account).Namespace).ToList())
        {
            var table = ToSnakeCase(entityType.ClrType.Name);
            table = table.EndsWith("y", StringComparison.Ordinal) ? table[..^1] + "ies" : table + "s";
            var builder = modelBuilder.Entity(entityType.ClrType);
            var enumProperties = entityType.GetProperties().Where(p => p.ClrType.IsEnum).ToList();
            if (Database.IsRelational())
            {
                builder.ToTable(table, tableBuilder =>
                {
                    foreach (var enumProperty in enumProperties)
                    {
                        var values = string.Join(", ", Enum.GetValues(enumProperty.ClrType).Cast<object>().Select(v => Convert.ToInt32(v)));
                        tableBuilder.HasCheckConstraint(
                            $"ck_{table}_{ToSnakeCase(enumProperty.Name)}",
                            $"\"{ToSnakeCase(enumProperty.Name)}\" IN ({values})");
                    }
                });
            }
            else
            {
                builder.ToTable(table);
            }
            foreach (var property in entityType.GetProperties().ToList())
            {
                var propertyBuilder = builder.Property(property.Name);
                propertyBuilder.HasColumnName(ToSnakeCase(property.Name));
                if (property.ClrType == typeof(string))
                {
                    propertyBuilder.HasMaxLength(MaxLengthFor(property.Name));
                }
            }
            // PostgreSQL xmin optimistic concurrency; ignored as a mapped
            // shadow column by non-relational providers used in tests.
            if (Database.IsRelational())
            {
                builder.Property<uint>("xmin").HasColumnName("xmin")
                    .IsConcurrencyToken().ValueGeneratedOnAddOrUpdate();
            }
        }

        // Explicit restrictive foreign keys for every domain reference.
        ForeignKey<ExternalIdentity, Account>(modelBuilder, e => e.AccountId);
        ForeignKey<ExternalIdentity, Provider>(modelBuilder, e => e.ProviderId);
        ForeignKey<ExternalIdentityLinkEvent, ExternalIdentity>(modelBuilder, e => e.ExternalIdentityId);
        ForeignKey<ExternalIdentityLinkEvent, Account>(modelBuilder, e => e.AccountId);
        ForeignKey<ClientRedirectUri, OidcClient>(modelBuilder, e => e.OidcClientId);
        ForeignKey<ClientProviderPolicy, OidcClient>(modelBuilder, e => e.OidcClientId);
        ForeignKey<ClientProviderPolicy, Provider>(modelBuilder, e => e.ProviderId);
        ForeignKey<ClientAssignment, Account>(modelBuilder, e => e.AccountId);
        ForeignKey<ClientAssignment, OidcClient>(modelBuilder, e => e.OidcClientId);
        ForeignKey<UserConsent, Account>(modelBuilder, e => e.AccountId);
        ForeignKey<UserConsent, OidcClient>(modelBuilder, e => e.OidcClientId);
        ForeignKey<UserConsentEvent, UserConsent>(modelBuilder, e => e.UserConsentId);
        ForeignKey<OpSession, Account>(modelBuilder, e => e.AccountId);
        ForeignKey<AuthenticationEvent, OpSession>(modelBuilder, e => e.OpSessionId);
        ForeignKey<AuthenticationEvent, ExternalIdentity>(modelBuilder, e => e.ExternalIdentityId);
        ForeignKey<AuthenticationEvent, Provider>(modelBuilder, e => e.ProviderId);
        ForeignKey<AuthenticationEventDependency, AuthenticationEvent>(modelBuilder, e => e.AuthenticationEventId);
        ForeignKey<AuthenticationEventDependency, ExternalIdentity>(modelBuilder, e => e.ExternalIdentityId);
        ForeignKey<AuthenticationEventDependency, Provider>(modelBuilder, e => e.ProviderId);
        ForeignKey<AuthorizationTransaction, OidcClient>(modelBuilder, e => e.OidcClientId);
        ForeignKey<AuthorizationTransaction, Account>(modelBuilder, e => e.AccountId);
        ForeignKey<AuthorizationTransaction, OpSession>(modelBuilder, e => e.OpSessionId);
        ForeignKey<ClientGrant, Account>(modelBuilder, e => e.AccountId);
        ForeignKey<ClientGrant, OidcClient>(modelBuilder, e => e.OidcClientId);
        ForeignKey<RefreshTokenFamily, ClientGrant>(modelBuilder, e => e.ClientGrantId);
        ForeignKey<RefreshTokenFamily, OpSession>(modelBuilder, e => e.OpSessionId);
        ForeignKey<TokenSessionAssociation, OpSession>(modelBuilder, e => e.OpSessionId);
        ForeignKey<TokenSessionAssociation, OidcClient>(modelBuilder, e => e.OidcClientId);
        ForeignKey<TokenSessionAssociation, ClientGrant>(modelBuilder, e => e.ClientGrantId);
        ForeignKey<TokenSessionAssociation, RefreshTokenFamily>(modelBuilder, e => e.RefreshTokenFamilyId);
        ForeignKey<RefreshTokenRecord, RefreshTokenFamily>(modelBuilder, e => e.RefreshTokenFamilyId);
        ForeignKey<RefreshTokenRecord, RefreshTokenRecord>(modelBuilder, e => e.ReplacementTokenId);
        ForeignKey<RevocationEvent, Account>(modelBuilder, e => e.AccountId);
        ForeignKey<LogoutDelivery, RevocationEvent>(modelBuilder, e => e.RevocationEventId);
        ForeignKey<LogoutDelivery, OidcClient>(modelBuilder, e => e.OidcClientId);
        ForeignKey<LogoutDeliveryAttempt, LogoutDelivery>(modelBuilder, e => e.LogoutDeliveryId);
        ForeignKey<SecurityAuditEvent, Account>(modelBuilder, e => e.AccountId);
        ForeignKey<OidcClient, Account>(modelBuilder, e => e.RequestedByAccountId);
        ForeignKey<OidcClient, Account>(modelBuilder, e => e.ResponsibleAccountId);
        ForeignKey<AdministratorBootstrap, Account>(modelBuilder, e => e.AccountId);

        modelBuilder.Entity<Account>().HasIndex(e => e.Subject).IsUnique();
        modelBuilder.Entity<Provider>().HasIndex(e => e.ProviderKey).IsUnique();
        // Unique per provider instance only while linked/active: identity is
        // bound to the instance that authenticated it, so two instances
        // sharing an issuer never share identities. After unlink + tombstone
        // expiry the same identity may be linked again via the controlled flow.
        var externalIdentityIndex = modelBuilder.Entity<ExternalIdentity>()
            .HasIndex(e => new { e.ProviderId, e.IssuerNamespace, e.ExactSubject }).IsUnique()
            .HasDatabaseName("ix_external_identities_provider_issuer_subject");
        if (Database.IsRelational())
        {
            externalIdentityIndex.HasFilter("\"state\" <> 2");
        }
        modelBuilder.Entity<OidcClient>().HasIndex(e => e.ClientId).IsUnique();
        modelBuilder.Entity<ClientRedirectUri>().HasIndex(e => new { e.OidcClientId, e.Kind, e.ExactUri }).IsUnique();
        modelBuilder.Entity<ClientProviderPolicy>().HasIndex(e => new { e.OidcClientId, e.ProviderId }).IsUnique();
        modelBuilder.Entity<ClientAssignment>().HasIndex(e => new { e.AccountId, e.OidcClientId }).IsUnique();
        modelBuilder.Entity<OpSession>().HasIndex(e => e.SessionIdHash).IsUnique();
        modelBuilder.Entity<ClientGrant>().HasIndex(e => new { e.AccountId, e.OidcClientId }).IsUnique();
        if (Database.IsRelational())
        {
            modelBuilder.Entity<RefreshTokenFamily>()
                .HasIndex(e => new { e.ClientGrantId, e.OpSessionId, e.Resource })
                .IsUnique()
                .HasDatabaseName("ix_refresh_families_active_resource")
                .HasFilter("\"state\" = 0");
        }
        modelBuilder.Entity<TokenSessionAssociation>().HasIndex(e => e.TokenEntryId)
            .IsUnique().HasDatabaseName("ix_token_session_associations_token_entry");
        modelBuilder.Entity<TokenSessionAssociation>().HasIndex(e => new { e.OpSessionId, e.OidcClientId })
            .HasDatabaseName("ix_token_session_associations_session_client");
        modelBuilder.Entity<TokenSessionAssociation>().HasIndex(e => e.RefreshTokenFamilyId)
            .HasDatabaseName("ix_token_session_associations_family");
        modelBuilder.Entity<RefreshTokenRecord>().HasIndex(e => e.KeyedHash).IsUnique();
        modelBuilder.Entity<LogoutDelivery>().HasIndex(e => e.DeduplicationKey).IsUnique();

        foreach (var relationship in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            relationship.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }

    private static void ForeignKey<TDependent, TPrincipal>(
        ModelBuilder modelBuilder,
        System.Linq.Expressions.Expression<Func<TDependent, object?>> foreignKey)
        where TDependent : Entity
        where TPrincipal : Entity =>
        modelBuilder.Entity<TDependent>()
            .HasOne<TPrincipal>().WithMany().HasForeignKey(foreignKey)
            .OnDelete(DeleteBehavior.Restrict);

    private static int MaxLengthFor(string name) => name switch
    {
        _ when name.Contains("Uri", StringComparison.Ordinal) => 2048,
        _ when name.Contains("Issuer", StringComparison.Ordinal) => 2048,
        _ when name.Contains("Scope", StringComparison.Ordinal) => 2048,
        _ when name.Contains("Secret", StringComparison.Ordinal) => 4096,
        _ when name.Contains("Encrypted", StringComparison.Ordinal) => 8192,
        _ when name.Contains("Payload", StringComparison.Ordinal) => 8192,
        _ when name.Contains("Metadata", StringComparison.Ordinal) => 8192,
        _ when name.Contains("Diagnostics", StringComparison.Ordinal) => 2048,
        _ when name.Contains("Hash", StringComparison.Ordinal) => 256,
        _ => 512
    };

    private static string ToSnakeCase(string value) =>
        string.Concat(value.Select((c, i) => i > 0 && char.IsUpper(c) ? "_" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));
}
