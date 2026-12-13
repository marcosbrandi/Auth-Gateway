using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuthGateway.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261213114723_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "accounts",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                subject = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                suspended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                closed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_accounts", x => x.id);
                table.CheckConstraint("ck_accounts_status", "\"status\" IN (0, 1, 2, 3)");
            });

        migrationBuilder.CreateTable(
            name: "oidc_clients",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                client_id = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                display_name = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                client_type = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                secret_verifier = table.Column<string>(type: "character varying(4096)", maxLength: 4096, nullable: true),
                previous_secret_verifier = table.Column<string>(type: "character varying(4096)", maxLength: 4096, nullable: true),
                previous_secret_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                backchannel_logout_uri = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                offline_access_credentialed = table.Column<bool>(type: "boolean", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_oidc_clients", x => x.id);
                table.CheckConstraint("ck_oidc_clients_client_type", "\"client_type\" IN (0, 1, 2)");
                table.CheckConstraint("ck_oidc_clients_status", "\"status\" IN (0, 1, 2, 3)");
            });

        migrationBuilder.CreateTable(
            name: "OpenIddictApplications",
            columns: table => new
            {
                Id = table.Column<string>(type: "text", nullable: false),
                ApplicationType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                ClientId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                ClientSecret = table.Column<string>(type: "text", nullable: true),
                ClientType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                ConcurrencyToken = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                ConsentType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                DisplayName = table.Column<string>(type: "text", nullable: true),
                DisplayNames = table.Column<string>(type: "text", nullable: true),
                JsonWebKeySet = table.Column<string>(type: "text", nullable: true),
                Permissions = table.Column<string>(type: "text", nullable: true),
                PostLogoutRedirectUris = table.Column<string>(type: "text", nullable: true),
                Properties = table.Column<string>(type: "text", nullable: true),
                RedirectUris = table.Column<string>(type: "text", nullable: true),
                Requirements = table.Column<string>(type: "text", nullable: true),
                Settings = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OpenIddictApplications", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "OpenIddictScopes",
            columns: table => new
            {
                Id = table.Column<string>(type: "text", nullable: false),
                ConcurrencyToken = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                Description = table.Column<string>(type: "text", nullable: true),
                Descriptions = table.Column<string>(type: "text", nullable: true),
                DisplayName = table.Column<string>(type: "text", nullable: true),
                DisplayNames = table.Column<string>(type: "text", nullable: true),
                Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                Properties = table.Column<string>(type: "text", nullable: true),
                Resources = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OpenIddictScopes", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "providers",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                provider_key = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                issuer = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                protocol_type = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                state = table.Column<int>(type: "integer", nullable: false),
                encrypted_secret = table.Column<string>(type: "character varying(4096)", maxLength: 4096, nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_providers", x => x.id);
                table.CheckConstraint("ck_providers_state", "\"state\" IN (0, 1)");
            });

        migrationBuilder.CreateTable(
            name: "security_outbox_events",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                event_type = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                aggregate_reference = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                safe_payload = table.Column<string>(type: "character varying(8192)", maxLength: 8192, nullable: false),
                payload_version = table.Column<int>(type: "integer", nullable: false),
                processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_security_outbox_events", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "op_sessions",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                session_id_hash = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                state = table.Column<int>(type: "integer", nullable: false),
                authenticated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                last_activity_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                idle_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                absolute_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                terminated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_op_sessions", x => x.id);
                table.CheckConstraint("ck_op_sessions_state", "\"state\" IN (0, 1, 2)");
                table.ForeignKey(
                    name: "FK_op_sessions_accounts_account_id",
                    column: x => x.account_id,
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "revocation_events",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: true),
                event_type = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                scope = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                affected_record_ids = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                actor = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                correlation_id = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_revocation_events", x => x.id);
                table.ForeignKey(
                    name: "FK_revocation_events_accounts_account_id",
                    column: x => x.account_id,
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "security_audit_events",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                event_type = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                actor = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                account_id = table.Column<Guid>(type: "uuid", nullable: true),
                target_type = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                target_id = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                correlation_id = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                outcome = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                safe_metadata = table.Column<string>(type: "character varying(8192)", maxLength: 8192, nullable: true),
                occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_security_audit_events", x => x.id);
                table.ForeignKey(
                    name: "FK_security_audit_events_accounts_account_id",
                    column: x => x.account_id,
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "client_assignments",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                oidc_client_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                source = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_client_assignments", x => x.id);
                table.CheckConstraint("ck_client_assignments_status", "\"status\" IN (0, 1, 2, 3)");
                table.ForeignKey(
                    name: "FK_client_assignments_accounts_account_id",
                    column: x => x.account_id,
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_client_assignments_oidc_clients_oidc_client_id",
                    column: x => x.oidc_client_id,
                    principalTable: "oidc_clients",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "client_grants",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                oidc_client_id = table.Column<Guid>(type: "uuid", nullable: false),
                scope_ceiling = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                authorization_version = table.Column<int>(type: "integer", nullable: false),
                state = table.Column<int>(type: "integer", nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_client_grants", x => x.id);
                table.CheckConstraint("ck_client_grants_state", "\"state\" IN (0, 1, 2, 3, 4)");
                table.ForeignKey(
                    name: "FK_client_grants_accounts_account_id",
                    column: x => x.account_id,
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_client_grants_oidc_clients_oidc_client_id",
                    column: x => x.oidc_client_id,
                    principalTable: "oidc_clients",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "client_redirect_uris",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                oidc_client_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                exact_uri = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_client_redirect_uris", x => x.id);
                table.ForeignKey(
                    name: "FK_client_redirect_uris_oidc_clients_oidc_client_id",
                    column: x => x.oidc_client_id,
                    principalTable: "oidc_clients",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "user_consents",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                oidc_client_id = table.Column<Guid>(type: "uuid", nullable: false),
                resource = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                scope_set = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                policy_version = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                granted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_user_consents", x => x.id);
                table.CheckConstraint("ck_user_consents_status", "\"status\" IN (0, 1, 2, 3, 4, 5)");
                table.ForeignKey(
                    name: "FK_user_consents_accounts_account_id",
                    column: x => x.account_id,
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_user_consents_oidc_clients_oidc_client_id",
                    column: x => x.oidc_client_id,
                    principalTable: "oidc_clients",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "OpenIddictAuthorizations",
            columns: table => new
            {
                Id = table.Column<string>(type: "text", nullable: false),
                ApplicationId = table.Column<string>(type: "text", nullable: true),
                ConcurrencyToken = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                Properties = table.Column<string>(type: "text", nullable: true),
                Scopes = table.Column<string>(type: "text", nullable: true),
                Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                Subject = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                Type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OpenIddictAuthorizations", x => x.Id);
                table.ForeignKey(
                    name: "FK_OpenIddictAuthorizations_OpenIddictApplications_Application~",
                    column: x => x.ApplicationId,
                    principalTable: "OpenIddictApplications",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "client_provider_policies",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                oidc_client_id = table.Column<Guid>(type: "uuid", nullable: false),
                provider_id = table.Column<Guid>(type: "uuid", nullable: false),
                allowed = table.Column<bool>(type: "boolean", nullable: false),
                policy_version = table.Column<int>(type: "integer", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_client_provider_policies", x => x.id);
                table.ForeignKey(
                    name: "FK_client_provider_policies_oidc_clients_oidc_client_id",
                    column: x => x.oidc_client_id,
                    principalTable: "oidc_clients",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_client_provider_policies_providers_provider_id",
                    column: x => x.provider_id,
                    principalTable: "providers",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "external_identities",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                provider_id = table.Column<Guid>(type: "uuid", nullable: false),
                issuer_namespace = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                exact_subject = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                state = table.Column<int>(type: "integer", nullable: false),
                linked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                unlinked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                tombstone_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_external_identities", x => x.id);
                table.CheckConstraint("ck_external_identities_state", "\"state\" IN (0, 1, 2)");
                table.ForeignKey(
                    name: "FK_external_identities_accounts_account_id",
                    column: x => x.account_id,
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_external_identities_providers_provider_id",
                    column: x => x.provider_id,
                    principalTable: "providers",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "authorization_transactions",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                oidc_client_id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: true),
                op_session_id = table.Column<Guid>(type: "uuid", nullable: true),
                exact_redirect_uri = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                requested_scopes = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                resource = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                code_challenge = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                code_challenge_method = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                state = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_authorization_transactions", x => x.id);
                table.ForeignKey(
                    name: "FK_authorization_transactions_accounts_account_id",
                    column: x => x.account_id,
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_authorization_transactions_oidc_clients_oidc_client_id",
                    column: x => x.oidc_client_id,
                    principalTable: "oidc_clients",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_authorization_transactions_op_sessions_op_session_id",
                    column: x => x.op_session_id,
                    principalTable: "op_sessions",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "logout_deliveries",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                revocation_event_id = table.Column<Guid>(type: "uuid", nullable: false),
                oidc_client_id = table.Column<Guid>(type: "uuid", nullable: false),
                target_session_id = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                target_subject = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                deduplication_key = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                state = table.Column<int>(type: "integer", nullable: false),
                encrypted_logout_token = table.Column<string>(type: "character varying(8192)", maxLength: 8192, nullable: true),
                attempt_count = table.Column<int>(type: "integer", nullable: false),
                next_attempt_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                last_attempt_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                acknowledged_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_logout_deliveries", x => x.id);
                table.CheckConstraint("ck_logout_deliveries_state", "\"state\" IN (0, 1, 2, 3, 4)");
                table.ForeignKey(
                    name: "FK_logout_deliveries_oidc_clients_oidc_client_id",
                    column: x => x.oidc_client_id,
                    principalTable: "oidc_clients",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_logout_deliveries_revocation_events_revocation_event_id",
                    column: x => x.revocation_event_id,
                    principalTable: "revocation_events",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "refresh_token_families",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                client_grant_id = table.Column<Guid>(type: "uuid", nullable: false),
                op_session_id = table.Column<Guid>(type: "uuid", nullable: false),
                resource = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                state = table.Column<int>(type: "integer", nullable: false),
                rotation_version = table.Column<int>(type: "integer", nullable: false),
                last_rotated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                absolute_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_refresh_token_families", x => x.id);
                table.CheckConstraint("ck_refresh_token_families_state", "\"state\" IN (0, 1, 2)");
                table.ForeignKey(
                    name: "FK_refresh_token_families_client_grants_client_grant_id",
                    column: x => x.client_grant_id,
                    principalTable: "client_grants",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_refresh_token_families_op_sessions_op_session_id",
                    column: x => x.op_session_id,
                    principalTable: "op_sessions",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "user_consent_events",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                user_consent_id = table.Column<Guid>(type: "uuid", nullable: false),
                event_type = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                actor = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                correlation_id = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_user_consent_events", x => x.id);
                table.ForeignKey(
                    name: "FK_user_consent_events_user_consents_user_consent_id",
                    column: x => x.user_consent_id,
                    principalTable: "user_consents",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "OpenIddictTokens",
            columns: table => new
            {
                Id = table.Column<string>(type: "text", nullable: false),
                ApplicationId = table.Column<string>(type: "text", nullable: true),
                AuthorizationId = table.Column<string>(type: "text", nullable: true),
                ConcurrencyToken = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                CreationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ExpirationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                Payload = table.Column<string>(type: "text", nullable: true),
                Properties = table.Column<string>(type: "text", nullable: true),
                RedemptionDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                ReferenceId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                Status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                Subject = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                Type = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OpenIddictTokens", x => x.Id);
                table.ForeignKey(
                    name: "FK_OpenIddictTokens_OpenIddictApplications_ApplicationId",
                    column: x => x.ApplicationId,
                    principalTable: "OpenIddictApplications",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_OpenIddictTokens_OpenIddictAuthorizations_AuthorizationId",
                    column: x => x.AuthorizationId,
                    principalTable: "OpenIddictAuthorizations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "authentication_events",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                op_session_id = table.Column<Guid>(type: "uuid", nullable: false),
                external_identity_id = table.Column<Guid>(type: "uuid", nullable: true),
                provider_id = table.Column<Guid>(type: "uuid", nullable: true),
                event_type = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                authenticated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                authentication_context_class = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                authentication_methods = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                correlation_id = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                result = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_authentication_events", x => x.id);
                table.ForeignKey(
                    name: "FK_authentication_events_external_identities_external_identity~",
                    column: x => x.external_identity_id,
                    principalTable: "external_identities",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_authentication_events_op_sessions_op_session_id",
                    column: x => x.op_session_id,
                    principalTable: "op_sessions",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_authentication_events_providers_provider_id",
                    column: x => x.provider_id,
                    principalTable: "providers",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "external_identity_link_events",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                external_identity_id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                event_type = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                actor = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                correlation_id = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_external_identity_link_events", x => x.id);
                table.ForeignKey(
                    name: "FK_external_identity_link_events_accounts_account_id",
                    column: x => x.account_id,
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_external_identity_link_events_external_identities_external_~",
                    column: x => x.external_identity_id,
                    principalTable: "external_identities",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "logout_delivery_attempts",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                logout_delivery_id = table.Column<Guid>(type: "uuid", nullable: false),
                attempted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                outcome = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                http_status = table.Column<int>(type: "integer", nullable: true),
                safe_diagnostics = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_logout_delivery_attempts", x => x.id);
                table.ForeignKey(
                    name: "FK_logout_delivery_attempts_logout_deliveries_logout_delivery_~",
                    column: x => x.logout_delivery_id,
                    principalTable: "logout_deliveries",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "refresh_token_records",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                refresh_token_family_id = table.Column<Guid>(type: "uuid", nullable: false),
                keyed_hash = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                consumed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                replacement_token_id = table.Column<Guid>(type: "uuid", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_refresh_token_records", x => x.id);
                table.ForeignKey(
                    name: "FK_refresh_token_records_refresh_token_families_refresh_token_~",
                    column: x => x.refresh_token_family_id,
                    principalTable: "refresh_token_families",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_refresh_token_records_refresh_token_records_replacement_tok~",
                    column: x => x.replacement_token_id,
                    principalTable: "refresh_token_records",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "authentication_event_dependencies",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                authentication_event_id = table.Column<Guid>(type: "uuid", nullable: false),
                external_identity_id = table.Column<Guid>(type: "uuid", nullable: true),
                provider_id = table.Column<Guid>(type: "uuid", nullable: true),
                purpose = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_authentication_event_dependencies", x => x.id);
                table.ForeignKey(
                    name: "FK_authentication_event_dependencies_authentication_events_aut~",
                    column: x => x.authentication_event_id,
                    principalTable: "authentication_events",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_authentication_event_dependencies_external_identities_exter~",
                    column: x => x.external_identity_id,
                    principalTable: "external_identities",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_authentication_event_dependencies_providers_provider_id",
                    column: x => x.provider_id,
                    principalTable: "providers",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_accounts_subject",
            table: "accounts",
            column: "subject",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_authentication_event_dependencies_authentication_event_id",
            table: "authentication_event_dependencies",
            column: "authentication_event_id");

        migrationBuilder.CreateIndex(
            name: "IX_authentication_event_dependencies_external_identity_id",
            table: "authentication_event_dependencies",
            column: "external_identity_id");

        migrationBuilder.CreateIndex(
            name: "IX_authentication_event_dependencies_provider_id",
            table: "authentication_event_dependencies",
            column: "provider_id");

        migrationBuilder.CreateIndex(
            name: "IX_authentication_events_external_identity_id",
            table: "authentication_events",
            column: "external_identity_id");

        migrationBuilder.CreateIndex(
            name: "IX_authentication_events_op_session_id",
            table: "authentication_events",
            column: "op_session_id");

        migrationBuilder.CreateIndex(
            name: "IX_authentication_events_provider_id",
            table: "authentication_events",
            column: "provider_id");

        migrationBuilder.CreateIndex(
            name: "IX_authorization_transactions_account_id",
            table: "authorization_transactions",
            column: "account_id");

        migrationBuilder.CreateIndex(
            name: "IX_authorization_transactions_oidc_client_id",
            table: "authorization_transactions",
            column: "oidc_client_id");

        migrationBuilder.CreateIndex(
            name: "IX_authorization_transactions_op_session_id",
            table: "authorization_transactions",
            column: "op_session_id");

        migrationBuilder.CreateIndex(
            name: "IX_client_assignments_account_id_oidc_client_id",
            table: "client_assignments",
            columns: new[] { "account_id", "oidc_client_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_client_assignments_oidc_client_id",
            table: "client_assignments",
            column: "oidc_client_id");

        migrationBuilder.CreateIndex(
            name: "IX_client_grants_account_id_oidc_client_id",
            table: "client_grants",
            columns: new[] { "account_id", "oidc_client_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_client_grants_oidc_client_id",
            table: "client_grants",
            column: "oidc_client_id");

        migrationBuilder.CreateIndex(
            name: "IX_client_provider_policies_oidc_client_id_provider_id",
            table: "client_provider_policies",
            columns: new[] { "oidc_client_id", "provider_id" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_client_provider_policies_provider_id",
            table: "client_provider_policies",
            column: "provider_id");

        migrationBuilder.CreateIndex(
            name: "IX_client_redirect_uris_oidc_client_id_kind_exact_uri",
            table: "client_redirect_uris",
            columns: new[] { "oidc_client_id", "kind", "exact_uri" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_external_identities_account_id",
            table: "external_identities",
            column: "account_id");

        migrationBuilder.CreateIndex(
            name: "IX_external_identities_issuer_namespace_exact_subject",
            table: "external_identities",
            columns: new[] { "issuer_namespace", "exact_subject" },
            unique: true,
            filter: "\"state\" <> 2");

        migrationBuilder.CreateIndex(
            name: "IX_external_identities_provider_id",
            table: "external_identities",
            column: "provider_id");

        migrationBuilder.CreateIndex(
            name: "IX_external_identity_link_events_account_id",
            table: "external_identity_link_events",
            column: "account_id");

        migrationBuilder.CreateIndex(
            name: "IX_external_identity_link_events_external_identity_id",
            table: "external_identity_link_events",
            column: "external_identity_id");

        migrationBuilder.CreateIndex(
            name: "IX_logout_deliveries_deduplication_key",
            table: "logout_deliveries",
            column: "deduplication_key",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_logout_deliveries_oidc_client_id",
            table: "logout_deliveries",
            column: "oidc_client_id");

        migrationBuilder.CreateIndex(
            name: "IX_logout_deliveries_revocation_event_id",
            table: "logout_deliveries",
            column: "revocation_event_id");

        migrationBuilder.CreateIndex(
            name: "IX_logout_delivery_attempts_logout_delivery_id",
            table: "logout_delivery_attempts",
            column: "logout_delivery_id");

        migrationBuilder.CreateIndex(
            name: "IX_oidc_clients_client_id",
            table: "oidc_clients",
            column: "client_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_op_sessions_account_id",
            table: "op_sessions",
            column: "account_id");

        migrationBuilder.CreateIndex(
            name: "IX_op_sessions_session_id_hash",
            table: "op_sessions",
            column: "session_id_hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_OpenIddictApplications_ClientId",
            table: "OpenIddictApplications",
            column: "ClientId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_OpenIddictAuthorizations_ApplicationId_Status_Subject_Type",
            table: "OpenIddictAuthorizations",
            columns: new[] { "ApplicationId", "Status", "Subject", "Type" });

        migrationBuilder.CreateIndex(
            name: "IX_OpenIddictScopes_Name",
            table: "OpenIddictScopes",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_OpenIddictTokens_ApplicationId_Status_Subject_Type",
            table: "OpenIddictTokens",
            columns: new[] { "ApplicationId", "Status", "Subject", "Type" });

        migrationBuilder.CreateIndex(
            name: "IX_OpenIddictTokens_AuthorizationId",
            table: "OpenIddictTokens",
            column: "AuthorizationId");

        migrationBuilder.CreateIndex(
            name: "IX_OpenIddictTokens_ReferenceId",
            table: "OpenIddictTokens",
            column: "ReferenceId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_providers_provider_key",
            table: "providers",
            column: "provider_key",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_refresh_token_families_client_grant_id",
            table: "refresh_token_families",
            column: "client_grant_id");

        migrationBuilder.CreateIndex(
            name: "IX_refresh_token_families_op_session_id",
            table: "refresh_token_families",
            column: "op_session_id");

        migrationBuilder.CreateIndex(
            name: "IX_refresh_token_records_keyed_hash",
            table: "refresh_token_records",
            column: "keyed_hash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_refresh_token_records_refresh_token_family_id",
            table: "refresh_token_records",
            column: "refresh_token_family_id");

        migrationBuilder.CreateIndex(
            name: "IX_refresh_token_records_replacement_token_id",
            table: "refresh_token_records",
            column: "replacement_token_id");

        migrationBuilder.CreateIndex(
            name: "IX_revocation_events_account_id",
            table: "revocation_events",
            column: "account_id");

        migrationBuilder.CreateIndex(
            name: "IX_security_audit_events_account_id",
            table: "security_audit_events",
            column: "account_id");

        migrationBuilder.CreateIndex(
            name: "IX_user_consent_events_user_consent_id",
            table: "user_consent_events",
            column: "user_consent_id");

        migrationBuilder.CreateIndex(
            name: "IX_user_consents_account_id",
            table: "user_consents",
            column: "account_id");

        migrationBuilder.CreateIndex(
            name: "IX_user_consents_oidc_client_id",
            table: "user_consents",
            column: "oidc_client_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "authentication_event_dependencies");

        migrationBuilder.DropTable(
            name: "authorization_transactions");

        migrationBuilder.DropTable(
            name: "client_assignments");

        migrationBuilder.DropTable(
            name: "client_provider_policies");

        migrationBuilder.DropTable(
            name: "client_redirect_uris");

        migrationBuilder.DropTable(
            name: "external_identity_link_events");

        migrationBuilder.DropTable(
            name: "logout_delivery_attempts");

        migrationBuilder.DropTable(
            name: "OpenIddictScopes");

        migrationBuilder.DropTable(
            name: "OpenIddictTokens");

        migrationBuilder.DropTable(
            name: "refresh_token_records");

        migrationBuilder.DropTable(
            name: "security_audit_events");

        migrationBuilder.DropTable(
            name: "security_outbox_events");

        migrationBuilder.DropTable(
            name: "user_consent_events");

        migrationBuilder.DropTable(
            name: "authentication_events");

        migrationBuilder.DropTable(
            name: "logout_deliveries");

        migrationBuilder.DropTable(
            name: "OpenIddictAuthorizations");

        migrationBuilder.DropTable(
            name: "refresh_token_families");

        migrationBuilder.DropTable(
            name: "user_consents");

        migrationBuilder.DropTable(
            name: "external_identities");

        migrationBuilder.DropTable(
            name: "revocation_events");

        migrationBuilder.DropTable(
            name: "OpenIddictApplications");

        migrationBuilder.DropTable(
            name: "client_grants");

        migrationBuilder.DropTable(
            name: "op_sessions");

        migrationBuilder.DropTable(
            name: "providers");

        migrationBuilder.DropTable(
            name: "oidc_clients");

        migrationBuilder.DropTable(
            name: "accounts");
    }
}
