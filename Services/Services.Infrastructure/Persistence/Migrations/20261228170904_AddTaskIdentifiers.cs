using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Services.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskIdentifiers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Number",
                table: "Tasks",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Key",
                table: "Projects",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ProjectKeys",
                columns: table => new
                {
                    SpaceId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectKeys", x => new { x.SpaceId, x.Key });
                    table.ForeignKey(
                        name: "FK_ProjectKeys_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectTaskCounters",
                columns: table => new
                {
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    LastNumber = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectTaskCounters", x => x.ProjectId);
                    table.ForeignKey(
                        name: "FK_ProjectTaskCounters_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TaskNumbers",
                columns: table => new
                {
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    TaskId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskNumbers", x => new { x.ProjectId, x.Number });
                    table.ForeignKey(
                        name: "FK_TaskNumbers_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TaskNumbers_Tasks_TaskId",
                        column: x => x.TaskId,
                        principalTable: "Tasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Los proyectos actuales reciben, del más antiguo al más nuevo, la misma clave que sugiere
            // ProjectKey.Suggest.
            migrationBuilder.Sql(
                """
                DO $$
                DECLARE
                    project RECORD;
                    word_count integer;
                    initials text;
                    letters text;
                    suggestion text;
                    candidate text;
                    suffix integer;
                BEGIN
                    FOR project IN
                        SELECT "Id", COALESCE("TeamId", "UserId") AS "SpaceId",
                            upper(regexp_replace(
                                normalize("Name", NFD), '[\u0300-\u036f]', '', 'g')) AS "Name"
                        FROM "Projects"
                        ORDER BY "CreatedAt", "Id"
                    LOOP
                        SELECT count(*),
                            left(ltrim(string_agg(left(word.found[1], 1), '' ORDER BY word.position), '0123456789'), 5),
                            left(ltrim(string_agg(word.found[1], '' ORDER BY word.position), '0123456789'), 3)
                        INTO word_count, initials, letters
                        FROM regexp_matches(project."Name", '[A-Z0-9]+', 'g')
                            WITH ORDINALITY AS word (found, position);

                        suggestion := CASE
                            WHEN word_count > 1 AND length(initials) > 1 THEN initials
                            WHEN length(letters) > 1 THEN letters
                            ELSE 'PROY'
                        END;
                        candidate := suggestion;
                        suffix := 2;

                        WHILE EXISTS (
                            SELECT 1 FROM "ProjectKeys"
                            WHERE "SpaceId" = project."SpaceId" AND "Key" = candidate)
                        LOOP
                            candidate := suggestion || suffix;
                            suffix := suffix + 1;
                        END LOOP;

                        INSERT INTO "ProjectKeys" ("SpaceId", "Key", "ProjectId")
                        VALUES (project."SpaceId", candidate, project."Id");

                        UPDATE "Projects" SET "Key" = candidate WHERE "Id" = project."Id";
                    END LOOP;
                END $$;
                """);

            // Las tareas actuales, incluidas las subtareas, se numeran por fecha de creación.
            migrationBuilder.Sql(
                """
                INSERT INTO "TaskNumbers" ("ProjectId", "Number", "TaskId")
                SELECT "ProjectId",
                    row_number() OVER (PARTITION BY "ProjectId" ORDER BY "CreatedAt", "Id"),
                    "Id"
                FROM "Tasks"
                WHERE "ProjectId" IS NOT NULL;

                UPDATE "Tasks" AS task
                SET "Number" = number."Number"
                FROM "TaskNumbers" AS number
                WHERE number."TaskId" = task."Id";

                INSERT INTO "ProjectTaskCounters" ("ProjectId", "LastNumber")
                SELECT project."Id", COALESCE(max(number."Number"), 0)
                FROM "Projects" AS project
                LEFT JOIN "TaskNumbers" AS number ON number."ProjectId" = project."Id"
                GROUP BY project."Id";
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Key",
                table: "Projects",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10,
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Tasks_Number",
                table: "Tasks",
                sql: "(\"ProjectId\" IS NULL) = (\"Number\" IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectKeys_ProjectId",
                table: "ProjectKeys",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskNumbers_TaskId_ProjectId",
                table: "TaskNumbers",
                columns: new[] { "TaskId", "ProjectId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProjectKeys");

            migrationBuilder.DropTable(
                name: "ProjectTaskCounters");

            migrationBuilder.DropTable(
                name: "TaskNumbers");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Tasks_Number",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "Number",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "Key",
                table: "Projects");
        }
    }
}
