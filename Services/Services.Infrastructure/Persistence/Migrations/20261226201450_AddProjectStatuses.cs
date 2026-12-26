using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Services.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectStatuses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "StatusId",
                table: "Tasks",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ProjectStatuses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    NormalizedName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Color = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    Group = table.Column<int>(type: "integer", nullable: false),
                    Position = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectStatuses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectStatuses_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_StatusId",
                table: "Tasks",
                column: "StatusId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectStatuses_ProjectId_NormalizedName",
                table: "ProjectStatuses",
                columns: new[] { "ProjectId", "NormalizedName" },
                unique: true);

            // Los proyectos actuales reciben los tres estatus iniciales, y sus tareas, el que
            // corresponde a su grupo.
            migrationBuilder.Sql(
                """
                INSERT INTO "ProjectStatuses" (
                    "Id", "ProjectId", "Name", "NormalizedName", "Color",
                    "Group", "Position", "CreatedAt", "UpdatedAt")
                SELECT gen_random_uuid(), project."Id", initial."Name",
                    initial."NormalizedName", initial."Color", initial."Group", 0, now(), now()
                FROM "Projects" AS project
                CROSS JOIN (VALUES
                    ('Pendiente', 'PENDIENTE', '#F59E0B', 1),
                    ('En progreso', 'EN PROGRESO', '#3B82F6', 2),
                    ('Completada', 'COMPLETADA', '#10B981', 3)
                ) AS initial ("Name", "NormalizedName", "Color", "Group");

                UPDATE "Tasks" AS task
                SET "StatusId" = status."Id"
                FROM "ProjectStatuses" AS status
                WHERE status."ProjectId" = task."ProjectId"
                    AND status."Group" = task."Status";
                """);

            migrationBuilder.AddForeignKey(
                name: "FK_Tasks_ProjectStatuses_StatusId",
                table: "Tasks",
                column: "StatusId",
                principalTable: "ProjectStatuses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tasks_ProjectStatuses_StatusId",
                table: "Tasks");

            migrationBuilder.DropTable(
                name: "ProjectStatuses");

            migrationBuilder.DropIndex(
                name: "IX_Tasks_StatusId",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "StatusId",
                table: "Tasks");
        }
    }
}
