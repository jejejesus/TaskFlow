using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Services.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_UserMentions_TaskId_MentionedUserId",
                table: "UserMentions");

            migrationBuilder.AddColumn<Guid>(
                name: "CommentId",
                table: "UserMentions",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TaskComments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TaskId = table.Column<Guid>(type: "uuid", nullable: false),
                    AuthorId = table.Column<Guid>(type: "uuid", nullable: false),
                    Body = table.Column<string>(type: "character varying(5000)", maxLength: 5000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EditedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskComments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TaskComments_Tasks_TaskId",
                        column: x => x.TaskId,
                        principalTable: "Tasks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TaskComments_Users_AuthorId",
                        column: x => x.AuthorId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CommentReactions",
                columns: table => new
                {
                    CommentId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Emoji = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommentReactions", x => new { x.CommentId, x.UserId, x.Emoji });
                    table.ForeignKey(
                        name: "FK_CommentReactions_TaskComments_CommentId",
                        column: x => x.CommentId,
                        principalTable: "TaskComments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CommentReactions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UserMentions_CommentId_MentionedUserId",
                table: "UserMentions",
                columns: new[] { "CommentId", "MentionedUserId" },
                unique: true,
                filter: "\"CommentId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserMentions_TaskId_MentionedUserId",
                table: "UserMentions",
                columns: new[] { "TaskId", "MentionedUserId" },
                unique: true,
                filter: "\"CommentId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CommentReactions_UserId",
                table: "CommentReactions",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskComments_AuthorId",
                table: "TaskComments",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskComments_TaskId_CreatedAt_Id",
                table: "TaskComments",
                columns: new[] { "TaskId", "CreatedAt", "Id" });

            migrationBuilder.AddForeignKey(
                name: "FK_UserMentions_TaskComments_CommentId",
                table: "UserMentions",
                column: "CommentId",
                principalTable: "TaskComments",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Antes de los comentarios solo cabía una mención por persona y tarea.
            migrationBuilder.Sql(
                """
                DELETE FROM "UserMentions" WHERE "CommentId" IS NOT NULL
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_UserMentions_TaskComments_CommentId",
                table: "UserMentions");

            migrationBuilder.DropTable(
                name: "CommentReactions");

            migrationBuilder.DropTable(
                name: "TaskComments");

            migrationBuilder.DropIndex(
                name: "IX_UserMentions_CommentId_MentionedUserId",
                table: "UserMentions");

            migrationBuilder.DropIndex(
                name: "IX_UserMentions_TaskId_MentionedUserId",
                table: "UserMentions");

            migrationBuilder.DropColumn(
                name: "CommentId",
                table: "UserMentions");

            migrationBuilder.CreateIndex(
                name: "IX_UserMentions_TaskId_MentionedUserId",
                table: "UserMentions",
                columns: new[] { "TaskId", "MentionedUserId" },
                unique: true);
        }
    }
}
