using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotLab.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddedGitFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "release_branch_name",
                schema: "dotlab",
                table: "release",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "git_project_url",
                schema: "dotlab",
                table: "project",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "release_branch_name",
                schema: "dotlab",
                table: "release");

            migrationBuilder.DropColumn(
                name: "git_project_url",
                schema: "dotlab",
                table: "project");
        }
    }
}
