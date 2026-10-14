using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolsNet.Infrastructure.Persistence.Migrations.Platform
{
    /// <inheritdoc />
    public partial class AddLanguages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "language",
                schema: "public",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CountryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_language", x => x.Id);
                    table.ForeignKey(
                        name: "FK_language_countries_CountryId",
                        column: x => x.CountryId,
                        principalSchema: "public",
                        principalTable: "countries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_language_CountryId",
                schema: "public",
                table: "language",
                column: "CountryId");

            migrationBuilder.Sql("""
                INSERT INTO public.countries ("Id", "Name", "CountryCode", "CreatedAt", "DeletedAt")
                SELECT gen_random_uuid(), seed."Name", seed."CountryCode", CURRENT_TIMESTAMP, NULL
                FROM (VALUES
                    ('England', 'en'),
                    ('Cymru', 'cy'),
                    ('España', 'es'),
                    ('България', 'bg')
                ) AS seed("Name", "CountryCode")
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM public.countries country
                    WHERE country."Name" = seed."Name"
                      AND country."DeletedAt" IS NULL);

                INSERT INTO public.language ("Id", "CountryId", "Name", "CreatedAt", "DeletedAt")
                SELECT gen_random_uuid(), country."Id", seed."LanguageName", CURRENT_TIMESTAMP, NULL
                FROM (VALUES
                    ('England', 'English'),
                    ('Cymru', 'Saesneg'),
                    ('Cymru', 'Cymraeg'),
                    ('España', 'Español'),
                    ('България', 'Български'),
                    ('България', 'Английски')
                ) AS seed("CountryName", "LanguageName")
                INNER JOIN public.countries country
                    ON country."Name" = seed."CountryName"
                   AND country."DeletedAt" IS NULL
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM public.language language
                    WHERE language."CountryId" = country."Id"
                      AND language."Name" = seed."LanguageName"
                      AND language."DeletedAt" IS NULL);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "language",
                schema: "public");
        }
    }
}
