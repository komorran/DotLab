using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DotLab.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddReleaseTasks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_project_workflow_projects_project_id",
                schema: "dotlab",
                table: "project_workflow");

            migrationBuilder.CreateTable(
                name: "release_task",
                schema: "dotlab",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    release_id = table.Column<Guid>(type: "uuid", nullable: false),
                    key = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_release_task", x => x.id);
                    table.ForeignKey(
                        name: "fk_release_task_release_release_id",
                        column: x => x.release_id,
                        principalSchema: "dotlab",
                        principalTable: "release",
                        principalColumn: "id");
                });

            migrationBuilder.CreateIndex(
                name: "ix_release_task_release_id",
                schema: "dotlab",
                table: "release_task",
                column: "release_id");

            migrationBuilder.AddForeignKey(
                name: "fk_project_workflow_project_project_id",
                schema: "dotlab",
                table: "project_workflow",
                column: "project_id",
                principalSchema: "dotlab",
                principalTable: "project",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_project_workflow_project_project_id",
                schema: "dotlab",
                table: "project_workflow");

            migrationBuilder.DropTable(
                name: "release_task",
                schema: "dotlab");

            migrationBuilder.AddForeignKey(
                name: "fk_project_workflow_projects_project_id",
                schema: "dotlab",
                table: "project_workflow",
                column: "project_id",
                principalSchema: "dotlab",
                principalTable: "project",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
