using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolsNet.Infrastructure.Persistence.Migrations.School
{
    /// <inheritdoc />
    public partial class Phase6SchoolWebsite : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "school_websites",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SchoolName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Urn = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    Phase = table.Column<int>(type: "integer", nullable: false),
                    Address = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Phone = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                    PublicQueryContact = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    SencoName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_school_websites", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "website_pages",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WebsiteId = table.Column<Guid>(type: "uuid", nullable: false),
                    ParentPageId = table.Column<Guid>(type: "uuid", nullable: true),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    Kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    ComplianceItemId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    IsPublished = table.Column<bool>(type: "boolean", nullable: false),
                    AudienceYearGroup = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    AudienceGroupId = table.Column<Guid>(type: "uuid", nullable: true),
                    ContentJson = table.Column<string>(type: "jsonb", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_website_pages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_website_pages_school_websites_WebsiteId",
                        column: x => x.WebsiteId,
                        principalSchema: "public",
                        principalTable: "school_websites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "website_publication_links",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WebsiteId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequirementId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_website_publication_links", x => x.Id);
                    table.ForeignKey(
                        name: "FK_website_publication_links_school_websites_WebsiteId",
                        column: x => x.WebsiteId,
                        principalSchema: "public",
                        principalTable: "school_websites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_website_pages_ComplianceItemId",
                schema: "public",
                table: "website_pages",
                column: "ComplianceItemId",
                unique: true,
                filter: "\"ComplianceItemId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_website_pages_Slug",
                schema: "public",
                table: "website_pages",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_website_pages_WebsiteId",
                schema: "public",
                table: "website_pages",
                column: "WebsiteId");

            migrationBuilder.CreateIndex(
                name: "IX_website_publication_links_WebsiteId_RequirementId",
                schema: "public",
                table: "website_publication_links",
                columns: new[] { "WebsiteId", "RequirementId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "website_pages",
                schema: "public");

            migrationBuilder.DropTable(
                name: "website_publication_links",
                schema: "public");

            migrationBuilder.DropTable(
                name: "school_websites",
                schema: "public");
        }
    }
}
