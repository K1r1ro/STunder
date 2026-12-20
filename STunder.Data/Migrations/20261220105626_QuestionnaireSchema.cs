using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace STunder.Data.Migrations
{
    /// <inheritdoc />
    public partial class QuestionnaireSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Groups_Projects_project_id",
                table: "Groups");

            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Chats_chat_id",
                table: "Messages");

            migrationBuilder.DropTable(
                name: "Chats");

            migrationBuilder.DropTable(
                name: "Project_tags");

            migrationBuilder.DropTable(
                name: "Projects");

            migrationBuilder.DropColumn(
                name: "is_personal",
                table: "Groups");

            migrationBuilder.RenameColumn(
                name: "user_journal_id",
                table: "Users",
                newName: "UserJournalId");

            migrationBuilder.RenameColumn(
                name: "chat_id",
                table: "Messages",
                newName: "group_id");

            migrationBuilder.RenameIndex(
                name: "IX_Messages_chat_id",
                table: "Messages",
                newName: "IX_Messages_group_id");

            migrationBuilder.RenameColumn(
                name: "project_id",
                table: "Groups",
                newName: "questionnaire_id");

            migrationBuilder.RenameColumn(
                name: "message_id",
                table: "Groups",
                newName: "last_message_id");

            migrationBuilder.RenameIndex(
                name: "IX_Groups_project_id",
                table: "Groups",
                newName: "IX_Groups_questionnaire_id");

            migrationBuilder.AlterColumn<string>(
                name: "middle_name",
                table: "Users",
                type: "varchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "group",
                table: "Users",
                type: "varchar(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "char(10)");

            migrationBuilder.AlterColumn<int>(
                name: "gender",
                table: "Users",
                type: "int",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "tinyint(1)");

            migrationBuilder.AlterColumn<string>(
                name: "description",
                table: "Users",
                type: "varchar(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "birth_date",
                table: "Users",
                type: "date",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "date");

            migrationBuilder.AlterColumn<long>(
                name: "UserJournalId",
                table: "Users",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<DateTime>(
                name: "created_at",
                table: "Groups",
                type: "datetime(6)",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "title",
                table: "Groups",
                type: "varchar(80)",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "type",
                table: "Groups",
                type: "varchar(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "Questionnaires",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    owner_id = table.Column<int>(type: "int", nullable: false),
                    title = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false),
                    description = table.Column<string>(type: "varchar(2000)", maxLength: 2000, nullable: true),
                    status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    team_needed = table.Column<int>(type: "int", nullable: false),
                    team_filled = table.Column<int>(type: "int", nullable: false),
                    deadline = table.Column<DateTime>(type: "date", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Questionnaires", x => x.id);
                    table.ForeignKey(
                        name: "FK_Questionnaires_Users_owner_id",
                        column: x => x.owner_id,
                        principalTable: "Users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Questionnaire_tags",
                columns: table => new
                {
                    questionnaire_id = table.Column<int>(type: "int", nullable: false),
                    tag_id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Questionnaire_tags", x => new { x.questionnaire_id, x.tag_id });
                    table.ForeignKey(
                        name: "FK_Questionnaire_tags_Questionnaires_questionnaire_id",
                        column: x => x.questionnaire_id,
                        principalTable: "Questionnaires",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Questionnaire_tags_Tags_tag_id",
                        column: x => x.tag_id,
                        principalTable: "Tags",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Responses",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    questionnaire_id = table.Column<int>(type: "int", nullable: false),
                    candidate_id = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    decided_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    group_id = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Responses", x => x.id);
                    table.ForeignKey(
                        name: "FK_Responses_Groups_group_id",
                        column: x => x.group_id,
                        principalTable: "Groups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Responses_Questionnaires_questionnaire_id",
                        column: x => x.questionnaire_id,
                        principalTable: "Questionnaires",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Responses_Users_candidate_id",
                        column: x => x.candidate_id,
                        principalTable: "Users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ux_users_user_journal_id",
                table: "Users",
                column: "UserJournalId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_tags_name_tag",
                table: "Tags",
                column: "name_tag",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Groups_questionnaire_id_type",
                table: "Groups",
                columns: new[] { "questionnaire_id", "type" });

            migrationBuilder.CreateIndex(
                name: "IX_Questionnaire_tags_tag_id",
                table: "Questionnaire_tags",
                column: "tag_id");

            migrationBuilder.CreateIndex(
                name: "IX_Questionnaires_owner_id",
                table: "Questionnaires",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "IX_Responses_candidate_id",
                table: "Responses",
                column: "candidate_id");

            migrationBuilder.CreateIndex(
                name: "IX_Responses_group_id",
                table: "Responses",
                column: "group_id");

            migrationBuilder.CreateIndex(
                name: "ux_responses_questionnaire_candidate",
                table: "Responses",
                columns: new[] { "questionnaire_id", "candidate_id" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Groups_Questionnaires_questionnaire_id",
                table: "Groups",
                column: "questionnaire_id",
                principalTable: "Questionnaires",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Groups_group_id",
                table: "Messages",
                column: "group_id",
                principalTable: "Groups",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Groups_Questionnaires_questionnaire_id",
                table: "Groups");

            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Groups_group_id",
                table: "Messages");

            migrationBuilder.DropTable(
                name: "Questionnaire_tags");

            migrationBuilder.DropTable(
                name: "Responses");

            migrationBuilder.DropTable(
                name: "Questionnaires");

            migrationBuilder.DropIndex(
                name: "ux_users_user_journal_id",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "ux_tags_name_tag",
                table: "Tags");

            migrationBuilder.DropIndex(
                name: "IX_Groups_questionnaire_id_type",
                table: "Groups");

            migrationBuilder.DropColumn(
                name: "created_at",
                table: "Groups");

            migrationBuilder.DropColumn(
                name: "title",
                table: "Groups");

            migrationBuilder.DropColumn(
                name: "type",
                table: "Groups");

            migrationBuilder.RenameColumn(
                name: "UserJournalId",
                table: "Users",
                newName: "user_journal_id");

            migrationBuilder.RenameColumn(
                name: "group_id",
                table: "Messages",
                newName: "chat_id");

            migrationBuilder.RenameIndex(
                name: "IX_Messages_group_id",
                table: "Messages",
                newName: "IX_Messages_chat_id");

            migrationBuilder.RenameColumn(
                name: "questionnaire_id",
                table: "Groups",
                newName: "project_id");

            migrationBuilder.RenameColumn(
                name: "last_message_id",
                table: "Groups",
                newName: "message_id");

            migrationBuilder.RenameIndex(
                name: "IX_Groups_questionnaire_id",
                table: "Groups",
                newName: "IX_Groups_project_id");

            migrationBuilder.AlterColumn<string>(
                name: "middle_name",
                table: "Users",
                type: "varchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "varchar(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "group",
                table: "Users",
                type: "char(10)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(32)",
                oldMaxLength: 32);

            migrationBuilder.AlterColumn<bool>(
                name: "gender",
                table: "Users",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "description",
                table: "Users",
                type: "varchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "birth_date",
                table: "Users",
                type: "date",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "date",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "user_journal_id",
                table: "Users",
                type: "int",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<bool>(
                name: "is_personal",
                table: "Groups",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Chats",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    group_id = table.Column<int>(type: "int", nullable: false),
                    created_date = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    is_deleted = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    last_message_id = table.Column<int>(type: "int", nullable: true),
                    title = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Chats", x => x.id);
                    table.ForeignKey(
                        name: "FK_Chats_Groups_group_id",
                        column: x => x.group_id,
                        principalTable: "Groups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Projects",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    user_id = table.Column<int>(type: "int", nullable: false),
                    code = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: true),
                    deadline = table.Column<DateTime>(type: "date", nullable: false),
                    description = table.Column<string>(type: "varchar(2000)", maxLength: 2000, nullable: false),
                    @event = table.Column<string>(name: "event", type: "varchar(200)", maxLength: 200, nullable: true),
                    image_url = table.Column<string>(type: "longtext", nullable: true),
                    title = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Projects", x => x.id);
                    table.ForeignKey(
                        name: "FK_Projects_Users_user_id",
                        column: x => x.user_id,
                        principalTable: "Users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "Project_tags",
                columns: table => new
                {
                    project_id = table.Column<int>(type: "int", nullable: false),
                    tag_id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Project_tags", x => new { x.project_id, x.tag_id });
                    table.ForeignKey(
                        name: "FK_Project_tags_Projects_project_id",
                        column: x => x.project_id,
                        principalTable: "Projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Project_tags_Tags_tag_id",
                        column: x => x.tag_id,
                        principalTable: "Tags",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Chats_group_id",
                table: "Chats",
                column: "group_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Project_tags_tag_id",
                table: "Project_tags",
                column: "tag_id");

            migrationBuilder.CreateIndex(
                name: "IX_Projects_user_id",
                table: "Projects",
                column: "user_id");

            migrationBuilder.AddForeignKey(
                name: "FK_Groups_Projects_project_id",
                table: "Groups",
                column: "project_id",
                principalTable: "Projects",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Chats_chat_id",
                table: "Messages",
                column: "chat_id",
                principalTable: "Chats",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
