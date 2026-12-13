using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuthGateway.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261213155539_AddProviderInstanceFields : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "client_id",
            table: "providers",
            type: "character varying(512)",
            maxLength: 512,
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "display_name",
            table: "providers",
            type: "character varying(512)",
            maxLength: 512,
            nullable: false,
            defaultValue: "");

        // Identity is bound to the provider instance: the unique index gains
        // provider_id so instances sharing an issuer never share identities.
        migrationBuilder.DropIndex(
            name: "ix_external_identities_issuer_namespace_exact_subject",
            table: "external_identities");

        migrationBuilder.CreateIndex(
            name: "ix_external_identities_provider_issuer_subject",
            table: "external_identities",
            columns: new[] { "provider_id", "issuer_namespace", "exact_subject" },
            unique: true,
            filter: "\"state\" <> 2");

        migrationBuilder.AddColumn<string>(
            name: "scopes",
            table: "providers",
            type: "character varying(2048)",
            maxLength: 2048,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_external_identities_provider_issuer_subject",
            table: "external_identities");

        migrationBuilder.CreateIndex(
            name: "ix_external_identities_issuer_namespace_exact_subject",
            table: "external_identities",
            columns: new[] { "issuer_namespace", "exact_subject" },
            unique: true,
            filter: "\"state\" <> 2");

        migrationBuilder.DropColumn(
            name: "client_id",
            table: "providers");

        migrationBuilder.DropColumn(
            name: "display_name",
            table: "providers");

        migrationBuilder.DropColumn(
            name: "scopes",
            table: "providers");
    }
}
