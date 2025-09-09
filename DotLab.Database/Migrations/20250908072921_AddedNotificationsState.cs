using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DotLab.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddedNotificationsState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_project_workflow_project_project_id",
                schema: "dotlab",
                table: "project_workflow");

            migrationBuilder.DropForeignKey(
                name: "fk_version_project_project_id",
                schema: "dotlab",
                table: "version");

            migrationBuilder.CreateTable(
                name: "release_notifications_state",
                schema: "dotlab",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    release_id = table.Column<Guid>(type: "uuid", nullable: false),
                    deadline_notification_sent = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_release_notifications_state", x => x.id);
                    table.ForeignKey(
                        name: "fk_release_notifications_state_releases_release_id",
                        column: x => x.release_id,
                        principalSchema: "dotlab",
                        principalTable: "release",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "ix_release_notifications_state_release_id",
                schema: "dotlab",
                table: "release_notifications_state",
                column: "release_id",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_project_workflow_project_project_id",
                schema: "dotlab",
                table: "project_workflow",
                column: "project_id",
                principalSchema: "dotlab",
                principalTable: "project",
                principalColumn: "id");

            migrationBuilder.AddForeignKey(
                name: "fk_version_project_project_id",
                schema: "dotlab",
                table: "version",
                column: "project_id",
                principalSchema: "dotlab",
                principalTable: "project",
                principalColumn: "id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_project_workflow_project_project_id",
                schema: "dotlab",
                table: "project_workflow");

            migrationBuilder.DropForeignKey(
                name: "fk_version_project_project_id",
                schema: "dotlab",
                table: "version");

            migrationBuilder.DropTable(
                name: "release_notifications_state",
                schema: "dotlab");

            migrationBuilder.AddForeignKey(
                name: "fk_project_workflow_project_project_id",
                schema: "dotlab",
                table: "project_workflow",
                column: "project_id",
                principalSchema: "dotlab",
                principalTable: "project",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "fk_version_project_project_id",
                schema: "dotlab",
                table: "version",
                column: "project_id",
                principalSchema: "dotlab",
                principalTable: "project",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
