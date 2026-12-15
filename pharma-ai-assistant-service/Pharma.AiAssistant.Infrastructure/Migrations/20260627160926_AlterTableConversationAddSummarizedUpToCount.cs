using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pharma.AiAssistant.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AlterTableConversationAddSummarizedUpToCount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "summarized_up_to_count",
                schema: "pharma_ai_assistant",
                table: "conversation",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "summarized_up_to_count",
                schema: "pharma_ai_assistant",
                table: "conversation");
        }
    }
}
