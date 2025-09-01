using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DotLab.Database.Migrations
{
    /// <inheritdoc />
    public partial class addedworkflows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_version_id",
                schema: "dotlab",
                table: "version");

            migrationBuilder.DropIndex(
                name: "ix_version_name",
                schema: "dotlab",
                table: "version");

            migrationBuilder.DropIndex(
                name: "ix_version_project_id",
                schema: "dotlab",
                table: "version");

            migrationBuilder.DropIndex(
                name: "ix_release_id",
                schema: "dotlab",
                table: "release");

            migrationBuilder.DropIndex(
                name: "ix_project_id",
                schema: "dotlab",
                table: "project");

            migrationBuilder.AlterColumn<string>(
                name: "status",
                schema: "dotlab",
                table: "release",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AlterColumn<string>(
                name: "current_step",
                schema: "dotlab",
                table: "release",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.CreateTable(
                name: "project_workflow",
                schema: "dotlab",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ready_to_release_status_name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ready_to_release_status_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    final_status_name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    final_status_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    project_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project_workflow", x => x.id);
                    table.ForeignKey(
                        name: "fk_project_workflow_projects_project_id",
                        column: x => x.project_id,
                        principalSchema: "dotlab",
                        principalTable: "project",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_version_project_id_name",
                schema: "dotlab",
                table: "version",
                columns: new[] { "project_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_project_workflow_project_id",
                schema: "dotlab",
                table: "project_workflow",
                column: "project_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "project_workflow",
                schema: "dotlab");

            migrationBuilder.DropIndex(
                name: "ix_version_project_id_name",
                schema: "dotlab",
                table: "version");

            migrationBuilder.AlterColumn<int>(
                name: "status",
                schema: "dotlab",
                table: "release",
                type: "integer",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64);

            migrationBuilder.AlterColumn<int>(
                name: "current_step",
                schema: "dotlab",
                table: "release",
                type: "integer",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64);

            migrationBuilder.CreateIndex(
                name: "ix_version_id",
                schema: "dotlab",
                table: "version",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "ix_version_name",
                schema: "dotlab",
                table: "version",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_version_project_id",
                schema: "dotlab",
                table: "version",
                column: "project_id");

            migrationBuilder.CreateIndex(
                name: "ix_release_id",
                schema: "dotlab",
                table: "release",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "ix_project_id",
                schema: "dotlab",
                table: "project",
                column: "id");
        }
    }
}
