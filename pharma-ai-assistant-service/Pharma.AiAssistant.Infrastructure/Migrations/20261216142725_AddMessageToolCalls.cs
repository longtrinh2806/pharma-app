using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pharma.AiAssistant.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMessageToolCalls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "tool_calls",
                schema: "pharma_ai_assistant",
                table: "message",
                type: "jsonb",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "tool_calls",
                schema: "pharma_ai_assistant",
                table: "message");
        }
    }
}
