using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AuthGateway.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261213163645_BindExternalIdentityToProviderInstance : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_external_identities_provider_id",
            table: "external_identities");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_external_identities_provider_id",
            table: "external_identities",
            column: "provider_id");
    }
}
