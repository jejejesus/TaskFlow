using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Services.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskFollowers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TaskFollowers",
                columns: table => new
                {
                    TaskId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsFollowing = table.Column<bool>(type: "boolean", nullable: false),
                    AppliedReasons = table.Column<int>(type: "integer", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskFollowers", x => new { x.TaskId, x.UserId });
                    table.ForeignKey(
                        name: "FK_TaskFollowers_Tasks_TaskId",
                        column: x => x.TaskId,
                        principalTable: "Tasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TaskFollowers_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TaskFollowers_UserId",
                table: "TaskFollowers",
                column: "UserId");

            // Siguen las tareas actuales quienes las crearon (1), sus responsables (2) y quienes
            // las comentaron (4), solo si todavía tienen acceso.
            migrationBuilder.Sql(
                """
                INSERT INTO "TaskFollowers"
                    ("TaskId", "UserId", "IsFollowing", "AppliedReasons", "UpdatedAt")
                SELECT person."TaskId", person."UserId", TRUE, bit_or(person."Reason"), now()
                FROM (
                    SELECT "Id" AS "TaskId", "UserId", 1 AS "Reason" FROM "Tasks"
                    UNION ALL
                    SELECT "TaskId", "UserId", 2 FROM "TaskAssignees"
                    UNION ALL
                    SELECT "TaskId", "AuthorId", 4 FROM "TaskComments"
                ) AS person
                JOIN "Tasks" AS task ON task."Id" = person."TaskId"
                LEFT JOIN "Tasks" AS parent ON parent."Id" = task."ParentTaskId"
                LEFT JOIN "Projects" AS project ON project."Id" = task."ProjectId"
                WHERE CASE
                    WHEN project."TeamId" IS NOT NULL THEN EXISTS (
                        SELECT 1 FROM "TeamMemberships" AS membership
                        WHERE membership."TeamId" = project."TeamId"
                            AND membership."UserId" = person."UserId")
                    ELSE person."UserId" =
                        COALESCE(project."UserId", parent."UserId", task."UserId")
                END
                GROUP BY person."TaskId", person."UserId";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TaskFollowers");
        }
    }
}
