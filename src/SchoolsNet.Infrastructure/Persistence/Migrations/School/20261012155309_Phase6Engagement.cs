using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolsNet.Infrastructure.Persistence.Migrations.School
{
    /// <inheritdoc />
    public partial class Phase6Engagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "communication_messages",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Channel = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Subject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Body = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    AudienceType = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    AudienceKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_communication_messages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "custom_recipient_lists",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_custom_recipient_lists", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "improvement_priorities",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    AcademicYear = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_improvement_priorities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "school_events",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    EventType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    StartsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EndsAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Location = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    CreatedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_school_events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "communication_recipients",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MessageId = table.Column<Guid>(type: "uuid", nullable: false),
                    ContactId = table.Column<Guid>(type: "uuid", nullable: false),
                    PupilId = table.Column<Guid>(type: "uuid", nullable: false),
                    Address = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    Status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Detail = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_communication_recipients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_communication_recipients_communication_messages_MessageId",
                        column: x => x.MessageId,
                        principalSchema: "public",
                        principalTable: "communication_messages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "custom_recipient_members",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ListId = table.Column<Guid>(type: "uuid", nullable: false),
                    PupilId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_custom_recipient_members", x => x.Id);
                    table.ForeignKey(
                        name: "FK_custom_recipient_members_custom_recipient_lists_ListId",
                        column: x => x.ListId,
                        principalSchema: "public",
                        principalTable: "custom_recipient_lists",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "lesson_observations",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TeacherStaffId = table.Column<Guid>(type: "uuid", nullable: false),
                    ObserverUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ImprovementPriorityId = table.Column<Guid>(type: "uuid", nullable: false),
                    ObservedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Subject = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    YearGroup = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Judgement = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_lesson_observations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_lesson_observations_improvement_priorities_ImprovementPrior~",
                        column: x => x.ImprovementPriorityId,
                        principalSchema: "public",
                        principalTable: "improvement_priorities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "event_assignments",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EventId = table.Column<Guid>(type: "uuid", nullable: false),
                    PupilId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsentStatus = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    AttendanceStatus = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    AssignedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_event_assignments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_event_assignments_school_events_EventId",
                        column: x => x.EventId,
                        principalSchema: "public",
                        principalTable: "school_events",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_communication_messages_CreatedAt",
                schema: "public",
                table: "communication_messages",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_communication_recipients_MessageId_ContactId_PupilId",
                schema: "public",
                table: "communication_recipients",
                columns: new[] { "MessageId", "ContactId", "PupilId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_custom_recipient_members_ListId_PupilId",
                schema: "public",
                table: "custom_recipient_members",
                columns: new[] { "ListId", "PupilId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_event_assignments_EventId_PupilId",
                schema: "public",
                table: "event_assignments",
                columns: new[] { "EventId", "PupilId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_improvement_priorities_AcademicYear",
                schema: "public",
                table: "improvement_priorities",
                column: "AcademicYear");

            migrationBuilder.CreateIndex(
                name: "IX_lesson_observations_ImprovementPriorityId",
                schema: "public",
                table: "lesson_observations",
                column: "ImprovementPriorityId");

            migrationBuilder.CreateIndex(
                name: "IX_school_events_StartsAt",
                schema: "public",
                table: "school_events",
                column: "StartsAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "communication_recipients",
                schema: "public");

            migrationBuilder.DropTable(
                name: "custom_recipient_members",
                schema: "public");

            migrationBuilder.DropTable(
                name: "event_assignments",
                schema: "public");

            migrationBuilder.DropTable(
                name: "lesson_observations",
                schema: "public");

            migrationBuilder.DropTable(
                name: "communication_messages",
                schema: "public");

            migrationBuilder.DropTable(
                name: "custom_recipient_lists",
                schema: "public");

            migrationBuilder.DropTable(
                name: "school_events",
                schema: "public");

            migrationBuilder.DropTable(
                name: "improvement_priorities",
                schema: "public");
        }
    }
}
