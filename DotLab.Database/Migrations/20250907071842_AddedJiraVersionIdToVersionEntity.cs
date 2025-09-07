using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotLab.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddedJiraVersionIdToVersionEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "jira_version_id",
                schema: "dotlab",
                table: "version",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "jira_version_id",
                schema: "dotlab",
                table: "version");
        }
    }
}
