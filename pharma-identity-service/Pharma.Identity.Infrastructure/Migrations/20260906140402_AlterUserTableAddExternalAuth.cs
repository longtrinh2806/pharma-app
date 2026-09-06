using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pharma.Identity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AlterUserTableAddExternalAuth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "auth_provider",
                schema: "pharma_identity",
                table: "user",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Local");

            migrationBuilder.AddColumn<string>(
                name: "external_id",
                schema: "pharma_identity",
                table: "user",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_email_verified",
                schema: "pharma_identity",
                table: "user",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "ix_user_external_id",
                schema: "pharma_identity",
                table: "user",
                column: "external_id",
                unique: true,
                filter: "external_id IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_user_external_id",
                schema: "pharma_identity",
                table: "user");

            migrationBuilder.DropColumn(
                name: "auth_provider",
                schema: "pharma_identity",
                table: "user");

            migrationBuilder.DropColumn(
                name: "external_id",
                schema: "pharma_identity",
                table: "user");

            migrationBuilder.DropColumn(
                name: "is_email_verified",
                schema: "pharma_identity",
                table: "user");
        }
    }
}
