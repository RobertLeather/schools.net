using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolsNet.Infrastructure.Persistence.Migrations.School
{
    /// <inheritdoc />
    public partial class Phase5Secondary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "analytics_interventions",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PupilId = table.Column<Guid>(type: "uuid", nullable: false),
                    Subject = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    AcademicYear = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    KeyStage = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Action = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    OpenedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpenedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ClosedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_analytics_interventions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "exam_entries",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PupilId = table.Column<Guid>(type: "uuid", nullable: false),
                    Qualification = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Subject = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Series = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    EntryCode = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    KeyStage = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    ResultGrade = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_exam_entries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "progress_records",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PupilId = table.Column<Guid>(type: "uuid", nullable: false),
                    Subject = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    AcademicYear = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Checkpoint = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    KeyStage = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    YearGroup = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    CurrentGrade = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    TargetGrade = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    Effort = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_progress_records", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sef_evidence",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AcademicYear = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    KeyStage = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    Aspect = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Judgement = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Statement = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sef_evidence", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_analytics_interventions_PupilId_Subject_AcademicYear",
                schema: "public",
                table: "analytics_interventions",
                columns: new[] { "PupilId", "Subject", "AcademicYear" },
                unique: true,
                filter: "\"Status\" = 'open'");

            migrationBuilder.CreateIndex(
                name: "IX_exam_entries_PupilId_Qualification_Subject_Series",
                schema: "public",
                table: "exam_entries",
                columns: new[] { "PupilId", "Qualification", "Subject", "Series" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_progress_records_PupilId_Subject_AcademicYear_Checkpoint",
                schema: "public",
                table: "progress_records",
                columns: new[] { "PupilId", "Subject", "AcademicYear", "Checkpoint" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sef_evidence_AcademicYear",
                schema: "public",
                table: "sef_evidence",
                column: "AcademicYear");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "analytics_interventions",
                schema: "public");

            migrationBuilder.DropTable(
                name: "exam_entries",
                schema: "public");

            migrationBuilder.DropTable(
                name: "progress_records",
                schema: "public");

            migrationBuilder.DropTable(
                name: "sef_evidence",
                schema: "public");
        }
    }
}
