using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace STunder.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionnaireEventName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "event_name",
                table: "Questionnaires",
                type: "varchar(100)",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "event_name",
                table: "Questionnaires");
        }
    }
}
