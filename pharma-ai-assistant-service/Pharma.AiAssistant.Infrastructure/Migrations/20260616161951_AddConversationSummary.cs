using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pharma.AiAssistant.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddConversationSummary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "summary",
                schema: "pharma_ai_assistant",
                table: "conversation",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "summary",
                schema: "pharma_ai_assistant",
                table: "conversation");
        }
    }
}
