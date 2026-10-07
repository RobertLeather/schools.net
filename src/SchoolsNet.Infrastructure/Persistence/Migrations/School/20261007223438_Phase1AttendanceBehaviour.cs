using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolsNet.Infrastructure.Persistence.Migrations.School
{
    /// <inheritdoc />
    public partial class Phase1AttendanceBehaviour : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "attendance_codes",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    StatisticalMeaning = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attendance_codes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "behaviour_incidents",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Location = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Category = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    LinkedSafeguardingConcernId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_behaviour_incidents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "safeguarding_concerns",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PupilId = table.Column<Guid>(type: "uuid", nullable: false),
                    OccurredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Category = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    LinkedIncidentId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_safeguarding_concerns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_safeguarding_concerns_pupils_PupilId",
                        column: x => x.PupilId,
                        principalSchema: "public",
                        principalTable: "pupils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "send_plans",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PupilId = table.Column<Guid>(type: "uuid", nullable: false),
                    PlanType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Summary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    ReviewDate = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_send_plans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_send_plans_pupils_PupilId",
                        column: x => x.PupilId,
                        principalSchema: "public",
                        principalTable: "pupils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "teaching_groups",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    YearGroup = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    GroupType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teaching_groups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "behaviour_involvements",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IncidentId = table.Column<Guid>(type: "uuid", nullable: false),
                    PupilId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_behaviour_involvements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_behaviour_involvements_behaviour_incidents_IncidentId",
                        column: x => x.IncidentId,
                        principalSchema: "public",
                        principalTable: "behaviour_incidents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_behaviour_involvements_pupils_PupilId",
                        column: x => x.PupilId,
                        principalSchema: "public",
                        principalTable: "pupils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "behaviour_outcomes",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    IncidentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Sanction = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_behaviour_outcomes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_behaviour_outcomes_behaviour_incidents_IncidentId",
                        column: x => x.IncidentId,
                        principalSchema: "public",
                        principalTable: "behaviour_incidents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "attendance_registers",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TeachingGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Session = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    TakenByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TakenAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attendance_registers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_attendance_registers_teaching_groups_TeachingGroupId",
                        column: x => x.TeachingGroupId,
                        principalSchema: "public",
                        principalTable: "teaching_groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "group_memberships",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TeachingGroupId = table.Column<Guid>(type: "uuid", nullable: false),
                    PupilId = table.Column<Guid>(type: "uuid", nullable: false),
                    JoinedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_group_memberships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_group_memberships_pupils_PupilId",
                        column: x => x.PupilId,
                        principalSchema: "public",
                        principalTable: "pupils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_group_memberships_teaching_groups_TeachingGroupId",
                        column: x => x.TeachingGroupId,
                        principalSchema: "public",
                        principalTable: "teaching_groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "attendance_marks",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RegisterId = table.Column<Guid>(type: "uuid", nullable: false),
                    PupilId = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    MarkedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    MarkedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    LastAmendedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastAmendedByUserId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attendance_marks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_attendance_marks_attendance_registers_RegisterId",
                        column: x => x.RegisterId,
                        principalSchema: "public",
                        principalTable: "attendance_registers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_attendance_marks_pupils_PupilId",
                        column: x => x.PupilId,
                        principalSchema: "public",
                        principalTable: "pupils",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_attendance_codes_Code",
                schema: "public",
                table: "attendance_codes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_attendance_marks_PupilId",
                schema: "public",
                table: "attendance_marks",
                column: "PupilId");

            migrationBuilder.CreateIndex(
                name: "IX_attendance_marks_RegisterId_PupilId",
                schema: "public",
                table: "attendance_marks",
                columns: new[] { "RegisterId", "PupilId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_attendance_registers_TeachingGroupId_SessionDate_Session",
                schema: "public",
                table: "attendance_registers",
                columns: new[] { "TeachingGroupId", "SessionDate", "Session" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_behaviour_incidents_OccurredAt",
                schema: "public",
                table: "behaviour_incidents",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_behaviour_involvements_IncidentId_PupilId",
                schema: "public",
                table: "behaviour_involvements",
                columns: new[] { "IncidentId", "PupilId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_behaviour_involvements_PupilId",
                schema: "public",
                table: "behaviour_involvements",
                column: "PupilId");

            migrationBuilder.CreateIndex(
                name: "IX_behaviour_outcomes_IncidentId",
                schema: "public",
                table: "behaviour_outcomes",
                column: "IncidentId");

            migrationBuilder.CreateIndex(
                name: "IX_group_memberships_PupilId",
                schema: "public",
                table: "group_memberships",
                column: "PupilId");

            migrationBuilder.CreateIndex(
                name: "IX_group_memberships_TeachingGroupId_PupilId",
                schema: "public",
                table: "group_memberships",
                columns: new[] { "TeachingGroupId", "PupilId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_safeguarding_concerns_PupilId",
                schema: "public",
                table: "safeguarding_concerns",
                column: "PupilId");

            migrationBuilder.CreateIndex(
                name: "IX_send_plans_PupilId",
                schema: "public",
                table: "send_plans",
                column: "PupilId");

            migrationBuilder.CreateIndex(
                name: "IX_teaching_groups_Code",
                schema: "public",
                table: "teaching_groups",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "attendance_codes",
                schema: "public");

            migrationBuilder.DropTable(
                name: "attendance_marks",
                schema: "public");

            migrationBuilder.DropTable(
                name: "behaviour_involvements",
                schema: "public");

            migrationBuilder.DropTable(
                name: "behaviour_outcomes",
                schema: "public");

            migrationBuilder.DropTable(
                name: "group_memberships",
                schema: "public");

            migrationBuilder.DropTable(
                name: "safeguarding_concerns",
                schema: "public");

            migrationBuilder.DropTable(
                name: "send_plans",
                schema: "public");

            migrationBuilder.DropTable(
                name: "attendance_registers",
                schema: "public");

            migrationBuilder.DropTable(
                name: "behaviour_incidents",
                schema: "public");

            migrationBuilder.DropTable(
                name: "teaching_groups",
                schema: "public");
        }
    }
}
