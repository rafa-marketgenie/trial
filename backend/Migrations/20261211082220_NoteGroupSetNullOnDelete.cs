using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace trial.Migrations
{
    /// <inheritdoc />
    public partial class NoteGroupSetNullOnDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notes_NoteGroups_GroupId",
                table: "Notes");

            migrationBuilder.AddForeignKey(
                name: "FK_Notes_NoteGroups_GroupId",
                table: "Notes",
                column: "GroupId",
                principalTable: "NoteGroups",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notes_NoteGroups_GroupId",
                table: "Notes");

            migrationBuilder.AddForeignKey(
                name: "FK_Notes_NoteGroups_GroupId",
                table: "Notes",
                column: "GroupId",
                principalTable: "NoteGroups",
                principalColumn: "Id");
        }
    }
}
