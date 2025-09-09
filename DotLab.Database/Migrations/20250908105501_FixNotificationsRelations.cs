using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotLab.Database.Migrations
{
    /// <inheritdoc />
    public partial class FixNotificationsRelations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_release_notifications_state_releases_release_id",
                schema: "dotlab",
                table: "release_notifications_state");

            migrationBuilder.AddForeignKey(
                name: "fk_release_notifications_state_releases_release_id",
                schema: "dotlab",
                table: "release_notifications_state",
                column: "release_id",
                principalSchema: "dotlab",
                principalTable: "release",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_release_notifications_state_releases_release_id",
                schema: "dotlab",
                table: "release_notifications_state");

            migrationBuilder.AddForeignKey(
                name: "fk_release_notifications_state_releases_release_id",
                schema: "dotlab",
                table: "release_notifications_state",
                column: "release_id",
                principalSchema: "dotlab",
                principalTable: "release",
                principalColumn: "id");
        }
    }
}
