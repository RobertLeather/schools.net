using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolsNet.Infrastructure.Persistence.Migrations.School
{
    /// <inheritdoc />
    public partial class Phase2MealsStatutory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "assessment_submissions",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentType = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    AcademicYear = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ValidatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SubmittedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    SubmissionArtefact = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_submissions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "census_returns",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ReturnType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    AcademicYear = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    CensusDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CollectedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ValidatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SubmittedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    SubmissionArtefact = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_census_returns", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ctf_exports",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Xml = table.Column<string>(type: "text", nullable: false),
                    PupilIdsCsv = table.Column<string>(type: "text", nullable: false),
                    PupilCount = table.Column<int>(type: "integer", nullable: false),
                    GeneratedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    GeneratedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ctf_exports", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ctf_imports",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SourceXml = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CreatedCount = table.Column<int>(type: "integer", nullable: false),
                    UpdatedCount = table.Column<int>(type: "integer", nullable: false),
                    SkippedCount = table.Column<int>(type: "integer", nullable: false),
                    ImportedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ImportedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ctf_imports", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "meal_eligibilities",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PupilId = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    DefaultChoice = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    EvidenceNotes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    UpdatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_meal_eligibilities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_meal_eligibilities_pupils_PupilId",
                        column: x => x.PupilId,
                        principalSchema: "public",
                        principalTable: "pupils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "meal_registers",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ServiceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    TakenByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TakenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_meal_registers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "statutory_assessments",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PupilId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessmentType = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Subject = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    AcademicYear = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Result = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ResultDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_statutory_assessments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_statutory_assessments_pupils_PupilId",
                        column: x => x.PupilId,
                        principalSchema: "public",
                        principalTable: "pupils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "assessment_validation_issues",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubmissionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ResultId = table.Column<Guid>(type: "uuid", nullable: true),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Severity = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Message = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_validation_issues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_validation_issues_assessment_submissions_Submiss~",
                        column: x => x.SubmissionId,
                        principalSchema: "public",
                        principalTable: "assessment_submissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "census_members",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CensusReturnId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceEntityType = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    SourceEntityId = table.Column<Guid>(type: "uuid", nullable: false),
                    GivenName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    FamilyName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Upn = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    DateOfBirth = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    YearGroup = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    RegistrationGroup = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    FsmEligibility = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    SessionsPossible = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    SessionsAttended = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    SendProvision = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    StaffCode = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    StartDate = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    EmploymentStatus = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_census_members", x => x.Id);
                    table.ForeignKey(
                        name: "FK_census_members_census_returns_CensusReturnId",
                        column: x => x.CensusReturnId,
                        principalSchema: "public",
                        principalTable: "census_returns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "census_overrides",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CensusReturnId = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    FieldName = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    PreviousValue = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    OverrideValue = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_census_overrides", x => x.Id);
                    table.ForeignKey(
                        name: "FK_census_overrides_census_returns_CensusReturnId",
                        column: x => x.CensusReturnId,
                        principalSchema: "public",
                        principalTable: "census_returns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "census_validation_issues",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CensusReturnId = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberId = table.Column<Guid>(type: "uuid", nullable: true),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Severity = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Message = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    FieldName = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_census_validation_issues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_census_validation_issues_census_returns_CensusReturnId",
                        column: x => x.CensusReturnId,
                        principalSchema: "public",
                        principalTable: "census_returns",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "s2s_transfers",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CtfExportId = table.Column<Guid>(type: "uuid", nullable: false),
                    Endpoint = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    HttpStatusCode = table.Column<int>(type: "integer", nullable: true),
                    Summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    SentByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_s2s_transfers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_s2s_transfers_ctf_exports_CtfExportId",
                        column: x => x.CtfExportId,
                        principalSchema: "public",
                        principalTable: "ctf_exports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ctf_conflicts",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ImportId = table.Column<Guid>(type: "uuid", nullable: false),
                    ExistingPupilId = table.Column<Guid>(type: "uuid", nullable: true),
                    IncomingUpn = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    IncomingGivenName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IncomingFamilyName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IncomingDateOfBirth = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Resolution = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    ResolvedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ctf_conflicts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ctf_conflicts_ctf_imports_ImportId",
                        column: x => x.ImportId,
                        principalSchema: "public",
                        principalTable: "ctf_imports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "meal_choices",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RegisterId = table.Column<Guid>(type: "uuid", nullable: false),
                    PupilId = table.Column<Guid>(type: "uuid", nullable: false),
                    Choice = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    IsException = table.Column<bool>(type: "boolean", nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_meal_choices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_meal_choices_meal_registers_RegisterId",
                        column: x => x.RegisterId,
                        principalSchema: "public",
                        principalTable: "meal_registers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_meal_choices_pupils_PupilId",
                        column: x => x.PupilId,
                        principalSchema: "public",
                        principalTable: "pupils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "assessment_submission_items",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SubmissionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ResultId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assessment_submission_items", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assessment_submission_items_assessment_submissions_Submissi~",
                        column: x => x.SubmissionId,
                        principalSchema: "public",
                        principalTable: "assessment_submissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_assessment_submission_items_statutory_assessments_ResultId",
                        column: x => x.ResultId,
                        principalSchema: "public",
                        principalTable: "statutory_assessments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assessment_submission_items_ResultId",
                schema: "public",
                table: "assessment_submission_items",
                column: "ResultId");

            migrationBuilder.CreateIndex(
                name: "IX_assessment_submission_items_SubmissionId_ResultId",
                schema: "public",
                table: "assessment_submission_items",
                columns: new[] { "SubmissionId", "ResultId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_assessment_validation_issues_SubmissionId",
                schema: "public",
                table: "assessment_validation_issues",
                column: "SubmissionId");

            migrationBuilder.CreateIndex(
                name: "IX_census_members_CensusReturnId",
                schema: "public",
                table: "census_members",
                column: "CensusReturnId");

            migrationBuilder.CreateIndex(
                name: "IX_census_overrides_CensusReturnId",
                schema: "public",
                table: "census_overrides",
                column: "CensusReturnId");

            migrationBuilder.CreateIndex(
                name: "IX_census_validation_issues_CensusReturnId",
                schema: "public",
                table: "census_validation_issues",
                column: "CensusReturnId");

            migrationBuilder.CreateIndex(
                name: "IX_ctf_conflicts_ImportId",
                schema: "public",
                table: "ctf_conflicts",
                column: "ImportId");

            migrationBuilder.CreateIndex(
                name: "IX_meal_choices_PupilId",
                schema: "public",
                table: "meal_choices",
                column: "PupilId");

            migrationBuilder.CreateIndex(
                name: "IX_meal_choices_RegisterId_PupilId",
                schema: "public",
                table: "meal_choices",
                columns: new[] { "RegisterId", "PupilId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_meal_eligibilities_PupilId",
                schema: "public",
                table: "meal_eligibilities",
                column: "PupilId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_meal_registers_ServiceDate",
                schema: "public",
                table: "meal_registers",
                column: "ServiceDate",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_s2s_transfers_CtfExportId",
                schema: "public",
                table: "s2s_transfers",
                column: "CtfExportId");

            migrationBuilder.CreateIndex(
                name: "IX_statutory_assessments_PupilId_AssessmentType_Subject_Academ~",
                schema: "public",
                table: "statutory_assessments",
                columns: new[] { "PupilId", "AssessmentType", "Subject", "AcademicYear" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assessment_submission_items",
                schema: "public");

            migrationBuilder.DropTable(
                name: "assessment_validation_issues",
                schema: "public");

            migrationBuilder.DropTable(
                name: "census_members",
                schema: "public");

            migrationBuilder.DropTable(
                name: "census_overrides",
                schema: "public");

            migrationBuilder.DropTable(
                name: "census_validation_issues",
                schema: "public");

            migrationBuilder.DropTable(
                name: "ctf_conflicts",
                schema: "public");

            migrationBuilder.DropTable(
                name: "meal_choices",
                schema: "public");

            migrationBuilder.DropTable(
                name: "meal_eligibilities",
                schema: "public");

            migrationBuilder.DropTable(
                name: "s2s_transfers",
                schema: "public");

            migrationBuilder.DropTable(
                name: "statutory_assessments",
                schema: "public");

            migrationBuilder.DropTable(
                name: "assessment_submissions",
                schema: "public");

            migrationBuilder.DropTable(
                name: "census_returns",
                schema: "public");

            migrationBuilder.DropTable(
                name: "ctf_imports",
                schema: "public");

            migrationBuilder.DropTable(
                name: "meal_registers",
                schema: "public");

            migrationBuilder.DropTable(
                name: "ctf_exports",
                schema: "public");
        }
    }
}
