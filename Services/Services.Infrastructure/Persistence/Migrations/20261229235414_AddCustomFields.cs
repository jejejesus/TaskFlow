using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Services.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_TaskHistoryChanges",
                table: "TaskHistoryChanges");

            migrationBuilder.AddColumn<Guid>(
                name: "Id",
                table: "TaskHistoryChanges",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()");

            // El valor predeterminado solo era para los cambios que ya existían.
            migrationBuilder.Sql(
                """ALTER TABLE "TaskHistoryChanges" ALTER COLUMN "Id" DROP DEFAULT;""");

            migrationBuilder.AddColumn<string>(
                name: "CustomFieldName",
                table: "TaskHistoryChanges",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CustomFieldType",
                table: "TaskHistoryChanges",
                type: "integer",
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_TaskHistoryChanges",
                table: "TaskHistoryChanges",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "CustomFields",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    IsRequired = table.Column<bool>(type: "boolean", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomFields", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomFields_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustomFieldOptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FieldId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomFieldOptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomFieldOptions_CustomFields_FieldId",
                        column: x => x.FieldId,
                        principalTable: "CustomFields",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustomFieldValues",
                columns: table => new
                {
                    TaskId = table.Column<Guid>(type: "uuid", nullable: false),
                    FieldId = table.Column<Guid>(type: "uuid", nullable: false),
                    Text = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Number = table.Column<decimal>(type: "numeric(15,4)", precision: 15, scale: 4, nullable: true),
                    Date = table.Column<DateOnly>(type: "date", nullable: true),
                    Checked = table.Column<bool>(type: "boolean", nullable: true),
                    OptionId = table.Column<Guid>(type: "uuid", nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomFieldValues", x => new { x.TaskId, x.FieldId });
                    table.CheckConstraint("CK_CustomFieldValues_OneValue", "num_nonnulls(\"Text\", \"Number\", \"Date\", \"Checked\", \"OptionId\", \"UserId\") = 1");
                    table.ForeignKey(
                        name: "FK_CustomFieldValues_CustomFieldOptions_OptionId",
                        column: x => x.OptionId,
                        principalTable: "CustomFieldOptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CustomFieldValues_CustomFields_FieldId",
                        column: x => x.FieldId,
                        principalTable: "CustomFields",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CustomFieldValues_Tasks_TaskId",
                        column: x => x.TaskId,
                        principalTable: "Tasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CustomFieldValues_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TaskHistoryChanges_EntryId",
                table: "TaskHistoryChanges",
                column: "EntryId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomFieldOptions_FieldId",
                table: "CustomFieldOptions",
                column: "FieldId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomFields_ProjectId_NormalizedName",
                table: "CustomFields",
                columns: new[] { "ProjectId", "NormalizedName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CustomFieldValues_FieldId",
                table: "CustomFieldValues",
                column: "FieldId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomFieldValues_OptionId",
                table: "CustomFieldValues",
                column: "OptionId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomFieldValues_UserId",
                table: "CustomFieldValues",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CustomFieldValues");

            migrationBuilder.DropTable(
                name: "CustomFieldOptions");

            migrationBuilder.DropTable(
                name: "CustomFields");

            // La versión anterior no conoce estos cambios, y no caben en su llave.
            migrationBuilder.Sql(
                """
                DELETE FROM "TaskHistoryChanges" WHERE "Field" = 15;
                DELETE FROM "TaskHistory" entry
                WHERE NOT EXISTS (
                    SELECT 1 FROM "TaskHistoryChanges" change WHERE change."EntryId" = entry."Id");
                """);

            migrationBuilder.DropPrimaryKey(
                name: "PK_TaskHistoryChanges",
                table: "TaskHistoryChanges");

            migrationBuilder.DropIndex(
                name: "IX_TaskHistoryChanges_EntryId",
                table: "TaskHistoryChanges");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "TaskHistoryChanges");

            migrationBuilder.DropColumn(
                name: "CustomFieldName",
                table: "TaskHistoryChanges");

            migrationBuilder.DropColumn(
                name: "CustomFieldType",
                table: "TaskHistoryChanges");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TaskHistoryChanges",
                table: "TaskHistoryChanges",
                columns: new[] { "EntryId", "Field" });
        }
    }
}
