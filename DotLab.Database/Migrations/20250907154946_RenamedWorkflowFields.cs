using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotLab.Database.Migrations
{
    /// <inheritdoc />
    public partial class RenamedWorkflowFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ready_to_release_status_id",
                schema: "dotlab",
                table: "project_workflow",
                newName: "ready_to_release_transition_id");

            migrationBuilder.RenameColumn(
                name: "final_status_id",
                schema: "dotlab",
                table: "project_workflow",
                newName: "final_transition_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ready_to_release_transition_id",
                schema: "dotlab",
                table: "project_workflow",
                newName: "ready_to_release_status_id");

            migrationBuilder.RenameColumn(
                name: "final_transition_id",
                schema: "dotlab",
                table: "project_workflow",
                newName: "final_status_id");
        }
    }
}
