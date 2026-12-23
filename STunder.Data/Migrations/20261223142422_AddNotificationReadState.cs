using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace STunder.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationReadState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "created_at",
                table: "Notifications",
                type: "datetime(6)",
                nullable: false,
                defaultValueSql: "CURRENT_TIMESTAMP(6)");

            migrationBuilder.AddColumn<bool>(
                name: "is_read",
                table: "Notifications",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "created_at",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "is_read",
                table: "Notifications");
        }
    }
}
