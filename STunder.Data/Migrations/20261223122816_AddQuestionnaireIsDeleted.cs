using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace STunder.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionnaireIsDeleted : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_deleted",
                table: "Questionnaires",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_deleted",
                table: "Questionnaires");
        }
    }
}
