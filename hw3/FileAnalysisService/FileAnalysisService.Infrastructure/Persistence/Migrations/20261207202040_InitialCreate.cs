using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace FileAnalysisService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "build_reports",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    submission_id = table.Column<Guid>(type: "uuid", nullable: false),
                    artifact_id = table.Column<Guid>(type: "uuid", nullable: false),
                    assignment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    student_id = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    student_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    original_file_name = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    file_size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    is_successful = table.Column<bool>(type: "boolean", nullable: false),
                    analyzer_version = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    duration = table.Column<TimeSpan>(type: "interval", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_build_reports", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "build_report_checks",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Outcome = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Message = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    Detail = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    report_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_build_report_checks", x => x.id);
                    table.ForeignKey(
                        name: "FK_build_report_checks_build_reports_report_id",
                        column: x => x.report_id,
                        principalTable: "build_reports",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_build_report_checks_report_id",
                table: "build_report_checks",
                column: "report_id");

            migrationBuilder.CreateIndex(
                name: "IX_build_reports_assignment_id",
                table: "build_reports",
                column: "assignment_id");

            migrationBuilder.CreateIndex(
                name: "IX_build_reports_assignment_id_is_successful",
                table: "build_reports",
                columns: new[] { "assignment_id", "is_successful" });

            migrationBuilder.CreateIndex(
                name: "IX_build_reports_submission_id",
                table: "build_reports",
                column: "submission_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "build_report_checks");

            migrationBuilder.DropTable(
                name: "build_reports");
        }
    }
}
