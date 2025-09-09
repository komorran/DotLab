using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotLab.Database.Migrations
{
    /// <inheritdoc />
    public partial class NotificationStateImproves : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "deadline_notification_sent",
                schema: "dotlab",
                table: "release_notifications_state",
                newName: "deadline_reached_notification_sent");

            migrationBuilder.AddColumn<bool>(
                name: "deadline_coming_notification_sent",
                schema: "dotlab",
                table: "release_notifications_state",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "deadline_coming_notification_sent",
                schema: "dotlab",
                table: "release_notifications_state");

            migrationBuilder.RenameColumn(
                name: "deadline_reached_notification_sent",
                schema: "dotlab",
                table: "release_notifications_state",
                newName: "deadline_notification_sent");
        }
    }
}
