using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FamilyBudget.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddNoteToTransfer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Note",
                table: "Transfers",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Note",
                table: "Transfers");
        }
    }
}
