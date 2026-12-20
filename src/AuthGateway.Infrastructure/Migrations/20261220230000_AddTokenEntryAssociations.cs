using System;
using AuthGateway.Infrastructure;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuthGateway.Infrastructure.Migrations;

[DbContext(typeof(AuthGatewayDbContext))]
[Migration("20261220230000_AddTokenEntryAssociations")]
public partial class AddTokenEntryAssociations : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE refresh_token_families AS family
            SET resource = client.client_id
            FROM client_grants AS grant_record
            INNER JOIN oidc_clients AS client ON client.id = grant_record.oidc_client_id
            WHERE family.client_grant_id = grant_record.id
              AND family.resource IS NULL;

            DO $resource_check$
            BEGIN
                IF EXISTS (
                    SELECT 1
                    FROM refresh_token_families
                    WHERE resource IS NULL
                ) THEN
                    RAISE EXCEPTION 'Cannot backfill refresh-token family resource: an owning grant/client could not be resolved.';
                END IF;
            END;
            $resource_check$;

            DO $family_check$
            BEGIN
                IF EXISTS (
                    SELECT 1
                    FROM refresh_token_families
                    WHERE state = 0
                    GROUP BY client_grant_id, op_session_id, resource
                    HAVING COUNT(*) > 1
                ) THEN
                    RAISE EXCEPTION 'Cannot enforce active refresh-family uniqueness: duplicate grant/session/resource families exist.';
                END IF;
            END;
            $family_check$;
            """);

        migrationBuilder.AlterColumn<string>(
            name: "resource",
            table: "refresh_token_families",
            type: "character varying(512)",
            maxLength: 512,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(512)",
            oldMaxLength: 512,
            oldNullable: true);

        migrationBuilder.CreateTable(
            name: "token_entry_associations",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                open_iddict_token_entry_id = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                op_session_id = table.Column<Guid>(type: "uuid", nullable: false),
                client_grant_id = table.Column<Guid>(type: "uuid", nullable: false),
                refresh_token_family_id = table.Column<Guid>(type: "uuid", nullable: true),
                token_type = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_token_entry_associations", x => x.id);
                table.ForeignKey(
                    name: "FK_token_entry_associations_client_grants_client_grant_id",
                    column: x => x.client_grant_id,
                    principalTable: "client_grants",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_token_entry_associations_op_sessions_op_session_id",
                    column: x => x.op_session_id,
                    principalTable: "op_sessions",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_token_entry_associations_refresh_token_families_refresh_token_family_id",
                    column: x => x.refresh_token_family_id,
                    principalTable: "refresh_token_families",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_token_entry_associations_client_grant_id",
            table: "token_entry_associations",
            column: "client_grant_id");

        migrationBuilder.CreateIndex(
            name: "IX_token_entry_associations_op_session_id",
            table: "token_entry_associations",
            column: "op_session_id");

        migrationBuilder.CreateIndex(
            name: "IX_token_entry_associations_open_iddict_token_entry_id",
            table: "token_entry_associations",
            column: "open_iddict_token_entry_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_token_entry_associations_refresh_token_family_id",
            table: "token_entry_associations",
            column: "refresh_token_family_id");

        migrationBuilder.DropIndex(
            name: "IX_refresh_token_families_client_grant_id",
            table: "refresh_token_families");

        migrationBuilder.CreateIndex(
            name: "UX_refresh_token_families_active_key",
            table: "refresh_token_families",
            columns: new[] { "client_grant_id", "op_session_id", "resource" },
            unique: true,
            filter: "\"state\" = 0");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "token_entry_associations");

        migrationBuilder.DropIndex(
            name: "UX_refresh_token_families_active_key",
            table: "refresh_token_families");

        migrationBuilder.CreateIndex(
            name: "IX_refresh_token_families_client_grant_id",
            table: "refresh_token_families",
            column: "client_grant_id");

        migrationBuilder.AlterColumn<string>(
            name: "resource",
            table: "refresh_token_families",
            type: "character varying(512)",
            maxLength: 512,
            nullable: true,
            oldClrType: typeof(string),
            oldType: "character varying(512)",
            oldMaxLength: 512);
    }
}
