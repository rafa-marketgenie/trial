using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace trial.Migrations
{
    /// <inheritdoc />
    public partial class NoteGroupOwner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OwnerId",
                table: "NoteGroups",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_NoteGroups_OwnerId",
                table: "NoteGroups",
                column: "OwnerId");

            migrationBuilder.AddForeignKey(
                name: "FK_NoteGroups_Users_OwnerId",
                table: "NoteGroups",
                column: "OwnerId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            // Global default groups (OwnerId = NULL). Plain INSERTs rather than HasData so we don't
            // pin IDs that could clash with groups already in the table. Note: groups that existed
            // before this migration also have OwnerId = NULL, so they become global and read-only.
            migrationBuilder.Sql(DefaultGroupsInsertSql);
        }

        private const string DefaultGroupNames = "N'Work', N'Personal', N'Ideas', N'To-do'";

        private const string DefaultGroupsInsertSql = """
            INSERT INTO NoteGroups (Name, Color, OwnerId) VALUES
                (N'Work',     N'#4F86F7', NULL),
                (N'Personal', N'#3CB371', NULL),
                (N'Ideas',    N'#F5B041', NULL),
                (N'To-do',    N'#E74C3C', NULL);
            """;

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($"DELETE FROM NoteGroups WHERE OwnerId IS NULL AND Name IN ({DefaultGroupNames});");

            migrationBuilder.DropForeignKey(
                name: "FK_NoteGroups_Users_OwnerId",
                table: "NoteGroups");

            migrationBuilder.DropIndex(
                name: "IX_NoteGroups_OwnerId",
                table: "NoteGroups");

            migrationBuilder.DropColumn(
                name: "OwnerId",
                table: "NoteGroups");
        }
    }
}
