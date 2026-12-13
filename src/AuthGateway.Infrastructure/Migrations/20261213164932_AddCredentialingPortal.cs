using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuthGateway.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261213164932_AddCredentialingPortal : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "ck_oidc_clients_status",
            table: "oidc_clients");

        migrationBuilder.AddColumn<string>(
            name: "last_test_outcome",
            table: "providers",
            type: "character varying(512)",
            maxLength: 512,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "last_tested_at",
            table: "providers",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "access_policy",
            table: "oidc_clients",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<string>(
            name: "environment",
            table: "oidc_clients",
            type: "character varying(512)",
            maxLength: 512,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<Guid>(
            name: "requested_by_account_id",
            table: "oidc_clients",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "responsible_account_id",
            table: "oidc_clients",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "administrator_granted_at",
            table: "accounts",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "is_administrator",
            table: "accounts",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateTable(
            name: "administrator_bootstraps",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                account_id = table.Column<Guid>(type: "uuid", nullable: false),
                consumed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_administrator_bootstraps", x => x.id);
                table.ForeignKey(
                    name: "FK_administrator_bootstraps_accounts_account_id",
                    column: x => x.account_id,
                    principalTable: "accounts",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_oidc_clients_requested_by_account_id",
            table: "oidc_clients",
            column: "requested_by_account_id");

        migrationBuilder.CreateIndex(
            name: "IX_oidc_clients_responsible_account_id",
            table: "oidc_clients",
            column: "responsible_account_id");

        migrationBuilder.AddCheckConstraint(
            name: "ck_oidc_clients_access_policy",
            table: "oidc_clients",
            sql: "\"access_policy\" IN (0, 1)");

        migrationBuilder.AddCheckConstraint(
            name: "ck_oidc_clients_status",
            table: "oidc_clients",
            sql: "\"status\" IN (0, 1, 2, 3, 4)");

        migrationBuilder.CreateIndex(
            name: "IX_administrator_bootstraps_account_id",
            table: "administrator_bootstraps",
            column: "account_id");

        migrationBuilder.AddForeignKey(
            name: "FK_oidc_clients_accounts_requested_by_account_id",
            table: "oidc_clients",
            column: "requested_by_account_id",
            principalTable: "accounts",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_oidc_clients_accounts_responsible_account_id",
            table: "oidc_clients",
            column: "responsible_account_id",
            principalTable: "accounts",
            principalColumn: "id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_oidc_clients_accounts_requested_by_account_id",
            table: "oidc_clients");

        migrationBuilder.DropForeignKey(
            name: "FK_oidc_clients_accounts_responsible_account_id",
            table: "oidc_clients");

        migrationBuilder.DropTable(
            name: "administrator_bootstraps");

        migrationBuilder.DropIndex(
            name: "IX_oidc_clients_requested_by_account_id",
            table: "oidc_clients");

        migrationBuilder.DropIndex(
            name: "IX_oidc_clients_responsible_account_id",
            table: "oidc_clients");

        migrationBuilder.DropCheckConstraint(
            name: "ck_oidc_clients_access_policy",
            table: "oidc_clients");

        migrationBuilder.DropCheckConstraint(
            name: "ck_oidc_clients_status",
            table: "oidc_clients");

        migrationBuilder.DropColumn(
            name: "last_test_outcome",
            table: "providers");

        migrationBuilder.DropColumn(
            name: "last_tested_at",
            table: "providers");

        migrationBuilder.DropColumn(
            name: "access_policy",
            table: "oidc_clients");

        migrationBuilder.DropColumn(
            name: "environment",
            table: "oidc_clients");

        migrationBuilder.DropColumn(
            name: "requested_by_account_id",
            table: "oidc_clients");

        migrationBuilder.DropColumn(
            name: "responsible_account_id",
            table: "oidc_clients");

        migrationBuilder.DropColumn(
            name: "administrator_granted_at",
            table: "accounts");

        migrationBuilder.DropColumn(
            name: "is_administrator",
            table: "accounts");

        migrationBuilder.AddCheckConstraint(
            name: "ck_oidc_clients_status",
            table: "oidc_clients",
            sql: "\"status\" IN (0, 1, 2, 3)");
    }
}
