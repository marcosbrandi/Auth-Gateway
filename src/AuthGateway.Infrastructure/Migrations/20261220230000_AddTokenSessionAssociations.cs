using System;
using AuthGateway.Infrastructure;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuthGateway.Infrastructure.Migrations;

[DbContext(typeof(AuthGatewayDbContext))]
[Migration("20261220230000_AddTokenSessionAssociations")]
public partial class AddTokenSessionAssociations : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE refresh_token_families AS family
            SET resource = client.client_id
            FROM client_grants AS grant_record
            JOIN oidc_clients AS client ON client.id = grant_record.oidc_client_id
            WHERE family.client_grant_id = grant_record.id AND family.resource IS NULL;
            """);
        migrationBuilder.Sql("""
            DO $$
            BEGIN
                IF EXISTS (
                    SELECT 1 FROM refresh_token_families
                    WHERE state = 0
                    GROUP BY client_grant_id, op_session_id, resource
                    HAVING COUNT(*) > 1
                ) THEN
                    RAISE EXCEPTION 'Duplicate active refresh families exist for a grant/session/resource.';
                END IF;
            END $$;
            """);
        migrationBuilder.AlterColumn<string>(
            name: "resource", table: "refresh_token_families", type: "character varying(512)",
            maxLength: 512, nullable: false, oldClrType: typeof(string),
            oldType: "character varying(512)", oldMaxLength: 512, oldNullable: true);
        migrationBuilder.CreateIndex(
            name: "ix_refresh_families_active_resource", table: "refresh_token_families",
            columns: new[] { "client_grant_id", "op_session_id", "resource" },
            unique: true, filter: "\"state\" = 0");

        migrationBuilder.CreateTable(
            name: "token_session_associations",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                token_entry_id = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                op_session_id = table.Column<Guid>(type: "uuid", nullable: false),
                oidc_client_id = table.Column<Guid>(type: "uuid", nullable: false),
                client_grant_id = table.Column<Guid>(type: "uuid", nullable: false),
                refresh_token_family_id = table.Column<Guid>(type: "uuid", nullable: true),
                resource = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                token_type = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_token_session_associations", x => x.id);
                table.ForeignKey("FK_token_session_associations_client_grants_client_grant_id",
                    x => x.client_grant_id, "client_grants", "id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_token_session_associations_oidc_clients_oidc_client_id",
                    x => x.oidc_client_id, "oidc_clients", "id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_token_session_associations_op_sessions_op_session_id",
                    x => x.op_session_id, "op_sessions", "id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_token_session_associations_refresh_token_families_refresh_token_family_id",
                    x => x.refresh_token_family_id, "refresh_token_families", "id", onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_token_session_associations_client_grant_id",
            "token_session_associations", "client_grant_id");
        migrationBuilder.CreateIndex("IX_token_session_associations_oidc_client_id",
            "token_session_associations", "oidc_client_id");
        migrationBuilder.CreateIndex("ix_token_session_associations_token_entry",
            "token_session_associations", "token_entry_id", unique: true);
        migrationBuilder.CreateIndex("ix_token_session_associations_session_client",
            "token_session_associations", new[] { "op_session_id", "oidc_client_id" });
        migrationBuilder.CreateIndex("ix_token_session_associations_family",
            "token_session_associations", "refresh_token_family_id");

        // Existing token entries cannot be mapped safely from nullable payloads.
        // Revoke them so clients must obtain new, fully associated tokens.
        migrationBuilder.Sql("""
            UPDATE "OpenIddictTokens" SET "Status" = 'revoked'
            WHERE "Status" = 'valid'
              AND "Type" IN ('authorization_code', 'access_token', 'id_token', 'refresh_token');
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("token_session_associations");
        migrationBuilder.DropIndex("ix_refresh_families_active_resource", "refresh_token_families");
        migrationBuilder.AlterColumn<string>(
            name: "resource", table: "refresh_token_families", type: "character varying(512)",
            maxLength: 512, nullable: true, oldClrType: typeof(string),
            oldType: "character varying(512)", oldMaxLength: 512);
    }
}
