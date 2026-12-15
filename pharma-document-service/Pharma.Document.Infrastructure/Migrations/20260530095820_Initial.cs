using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pharma.Document.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "pharma_document");

            migrationBuilder.CreateTable(
                name: "drug_class",
                schema: "pharma_document",
                columns: table => new
                {
                    drug_class_id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_drug_class", x => x.drug_class_id);
                });

            migrationBuilder.CreateTable(
                name: "drug_document",
                schema: "pharma_document",
                columns: table => new
                {
                    document_id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    drug_class_id = table.Column<Guid>(type: "uuid", nullable: true),
                    file_name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    drug_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    storage_key = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    chunk_count = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_by = table.Column<string>(type: "text", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_drug_document", x => x.document_id);
                    table.ForeignKey(
                        name: "fk_drug_document_drug_class_drug_class_id",
                        column: x => x.drug_class_id,
                        principalSchema: "pharma_document",
                        principalTable: "drug_class",
                        principalColumn: "drug_class_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "ix_drug_class_name",
                schema: "pharma_document",
                table: "drug_class",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_drug_document_drug_class_id",
                schema: "pharma_document",
                table: "drug_document",
                column: "drug_class_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "drug_document",
                schema: "pharma_document");

            migrationBuilder.DropTable(
                name: "drug_class",
                schema: "pharma_document");
        }
    }
}
