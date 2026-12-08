using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Services.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tasks_ProjectId",
                table: "Tasks");

            migrationBuilder.AddColumn<int>(
                name: "IssueNumber",
                table: "Tasks",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Key",
                table: "Projects",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "LeadUserId",
                table: "Projects",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "NextIssueNumber",
                table: "Projects",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "Projects",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Template",
                table: "Projects",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(
                """
                UPDATE "Projects"
                SET
                    "Status" = 1,
                    "Template" = 1,
                    "NextIssueNumber" = 1,
                    "LeadUserId" = "UserId";

                DO $$
                DECLARE
                    project RECORD;
                    base_key TEXT;
                    candidate TEXT;
                    suffix INTEGER;
                    used TEXT[] := ARRAY[]::TEXT[];
                BEGIN
                    FOR project IN
                        SELECT "Id", "Name"
                        FROM "Projects"
                        ORDER BY "CreatedAt", "Id"
                    LOOP
                        base_key := UPPER(REGEXP_REPLACE(
                            COALESCE(project."Name", ''),
                            '[^A-Za-z0-9]',
                            '',
                            'g'));

                        IF base_key = '' THEN
                            base_key := 'PROJ';
                        END IF;

                        IF base_key !~ '^[A-Z]' THEN
                            base_key := 'P' || base_key;
                        END IF;

                        base_key := LEFT(base_key, 6);

                        IF LENGTH(base_key) < 2 THEN
                            base_key := RPAD(base_key, 2, 'X');
                        END IF;

                        candidate := base_key;
                        suffix := 1;

                        WHILE candidate = ANY(used) LOOP
                            suffix := suffix + 1;
                            candidate :=
                                LEFT(
                                    base_key,
                                    GREATEST(2, 10 - LENGTH(suffix::text)))
                                || suffix::text;
                        END LOOP;

                        used := array_append(used, candidate);

                        UPDATE "Projects"
                        SET "Key" = candidate
                        WHERE "Id" = project."Id";
                    END LOOP;
                END $$;

                WITH numbered AS (
                    SELECT
                        "Id",
                        ROW_NUMBER() OVER (
                            PARTITION BY "ProjectId"
                            ORDER BY "CreatedAt", "Id") AS position
                    FROM "Tasks"
                    WHERE "ProjectId" IS NOT NULL
                )
                UPDATE "Tasks" AS task
                SET "IssueNumber" = numbered.position
                FROM numbered
                WHERE task."Id" = numbered."Id";

                UPDATE "Projects" AS project
                SET "NextIssueNumber" = COALESCE((
                    SELECT MAX(task."IssueNumber")
                    FROM "Tasks" AS task
                    WHERE task."ProjectId" = project."Id"), 0) + 1;
                """);

            migrationBuilder.CreateTable(
                name: "ProjectComponents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    LeadUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectComponents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectComponents_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProjectComponents_Users_LeadUserId",
                        column: x => x.LeadUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "ProjectSettings",
                columns: table => new
                {
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    EnableBoard = table.Column<bool>(type: "boolean", nullable: false),
                    EnableSprints = table.Column<bool>(type: "boolean", nullable: false),
                    EnableComponents = table.Column<bool>(type: "boolean", nullable: false),
                    EnableVersions = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectSettings", x => x.ProjectId);
                    table.ForeignKey(
                        name: "FK_ProjectSettings_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ReleaseDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProjectVersions_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_ProjectId_IssueNumber",
                table: "Tasks",
                columns: new[] { "ProjectId", "IssueNumber" },
                unique: true,
                filter: "\"IssueNumber\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Projects_Key",
                table: "Projects",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Projects_LeadUserId",
                table: "Projects",
                column: "LeadUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectComponents_LeadUserId",
                table: "ProjectComponents",
                column: "LeadUserId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectComponents_ProjectId",
                table: "ProjectComponents",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectComponents_ProjectId_Name",
                table: "ProjectComponents",
                columns: new[] { "ProjectId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectVersions_ProjectId",
                table: "ProjectVersions",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectVersions_ProjectId_Name",
                table: "ProjectVersions",
                columns: new[] { "ProjectId", "Name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Projects_Users_LeadUserId",
                table: "Projects",
                column: "LeadUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Projects_Users_LeadUserId",
                table: "Projects");

            migrationBuilder.DropTable(
                name: "ProjectComponents");

            migrationBuilder.DropTable(
                name: "ProjectSettings");

            migrationBuilder.DropTable(
                name: "ProjectVersions");

            migrationBuilder.DropIndex(
                name: "IX_Tasks_ProjectId_IssueNumber",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_Projects_Key",
                table: "Projects");

            migrationBuilder.DropIndex(
                name: "IX_Projects_LeadUserId",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "IssueNumber",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "Key",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "LeadUserId",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "NextIssueNumber",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "Template",
                table: "Projects");

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_ProjectId",
                table: "Tasks",
                column: "ProjectId");
        }
    }
}
