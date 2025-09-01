using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DotLab.Database.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dotlab");

            migrationBuilder.CreateTable(
                name: "project",
                schema: "dotlab",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    jira_project_id = table.Column<int>(type: "integer", nullable: false),
                    jira_component_name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    gitlab_repository_id = table.Column<int>(type: "integer", nullable: false),
                    notifications_channel_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_project", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "version",
                schema: "dotlab",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    project_id = table.Column<int>(type: "integer", nullable: false),
                    is_released = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_version", x => x.id);
                    table.ForeignKey(
                        name: "fk_version_project_project_id",
                        column: x => x.project_id,
                        principalSchema: "dotlab",
                        principalTable: "project",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "release",
                schema: "dotlab",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    version_id = table.Column<int>(type: "integer", nullable: false),
                    created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    planned_start = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    deadline = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    end = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    current_step = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    release_thread_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    merge_request_id = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_release", x => x.id);
                    table.ForeignKey(
                        name: "fk_release_versions_version_id",
                        column: x => x.version_id,
                        principalSchema: "dotlab",
                        principalTable: "version",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_project_id",
                schema: "dotlab",
                table: "project",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "ix_release_id",
                schema: "dotlab",
                table: "release",
                column: "id");

            migrationBuilder.CreateIndex(
                name: "ix_release_version_id",
                schema: "dotlab",
                table: "release",
                column: "version_id");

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "release",
                schema: "dotlab");

            migrationBuilder.DropTable(
                name: "version",
                schema: "dotlab");

            migrationBuilder.DropTable(
                name: "project",
                schema: "dotlab");
        }
    }
}
