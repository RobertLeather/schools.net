using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolsNet.Infrastructure.Persistence.Migrations.Platform
{
    /// <inheritdoc />
    public partial class AddSchoolYears : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "year",
                schema: "public",
                columns: table => new
                {
                    YearId = table.Column<Guid>(type: "uuid", nullable: false),
                    CountryId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    sequence = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_year", x => x.YearId);
                    table.ForeignKey(
                        name: "FK_year_countries_CountryId",
                        column: x => x.CountryId,
                        principalSchema: "public",
                        principalTable: "countries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_year_CountryId_Name",
                schema: "public",
                table: "year",
                columns: new[] { "CountryId", "Name" },
                unique: true,
                filter: "\"DeletedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_year_CountryId_sequence",
                schema: "public",
                table: "year",
                columns: new[] { "CountryId", "sequence" },
                unique: true,
                filter: "\"DeletedAt\" IS NULL");

            migrationBuilder.Sql("""
                INSERT INTO public.year ("YearId", "CountryId", "Name", "sequence", "CreatedAt", "DeletedAt")
                SELECT gen_random_uuid(), country."Id", seed."Name", seed."sequence", CURRENT_TIMESTAMP, NULL
                FROM (VALUES
                    ('England', 'Nursery', 1),
                    ('England', 'Reception', 2),
                    ('England', 'Year 1', 3),
                    ('England', 'Year 2', 4),
                    ('England', 'Year 3', 5),
                    ('England', 'Year 4', 6),
                    ('England', 'Year 5', 7),
                    ('England', 'Year 6', 8),
                    ('England', 'Year 7', 9),
                    ('England', 'Year 8', 10),
                    ('England', 'Year 9', 11),
                    ('England', 'Year 10', 12),
                    ('England', 'Year 11', 13),
                    ('England', 'Year 12', 14),
                    ('England', 'Year 13', 15),
                    ('Cymru', 'Meithrin', 1),
                    ('Cymru', 'Derbyn', 2),
                    ('Cymru', 'Blwyddyn 1', 3),
                    ('Cymru', 'Blwyddyn 2', 4),
                    ('Cymru', 'Blwyddyn 3', 5),
                    ('Cymru', 'Blwyddyn 4', 6),
                    ('Cymru', 'Blwyddyn 5', 7),
                    ('Cymru', 'Blwyddyn 6', 8),
                    ('Cymru', 'Blwyddyn 7', 9),
                    ('Cymru', 'Blwyddyn 8', 10),
                    ('Cymru', 'Blwyddyn 9', 11),
                    ('Cymru', 'Blwyddyn 10', 12),
                    ('Cymru', 'Blwyddyn 11', 13),
                    ('Cymru', 'Blwyddyn 12', 14),
                    ('Cymru', 'Blwyddyn 13', 15),
                    ('España', '0-1 años (Educación Infantil)', 1),
                    ('España', '1-2 años (Educación Infantil)', 2),
                    ('España', '2-3 años (Educación Infantil)', 3),
                    ('España', '3 años (Educación Infantil)', 4),
                    ('España', '4 años (Educación Infantil)', 5),
                    ('España', '5 años (Educación Infantil)', 6),
                    ('España', '1º de Primaria', 7),
                    ('España', '2º de Primaria', 8),
                    ('España', '3º de Primaria', 9),
                    ('España', '4º de Primaria', 10),
                    ('España', '5º de Primaria', 11),
                    ('España', '6º de Primaria', 12),
                    ('España', '1º de ESO', 13),
                    ('España', '2º de ESO', 14),
                    ('España', '3º de ESO', 15),
                    ('España', '4º de ESO', 16),
                    ('España', '1º de Bachillerato', 17),
                    ('España', '2º de Bachillerato', 18),
                    ('България', 'Яслена група', 1),
                    ('България', 'Първа група', 2),
                    ('България', 'Втора група', 3),
                    ('България', 'Трета подготвителна група', 4),
                    ('България', 'Четвърта подготвителна група', 5),
                    ('България', '1. клас', 6),
                    ('България', '2. клас', 7),
                    ('България', '3. клас', 8),
                    ('България', '4. клас', 9),
                    ('България', '5. клас', 10),
                    ('България', '6. клас', 11),
                    ('България', '7. клас', 12),
                    ('България', '8. клас', 13),
                    ('България', '9. клас', 14),
                    ('България', '10. клас', 15),
                    ('България', '11. клас', 16),
                    ('България', '12. клас', 17)
                ) AS seed("CountryName", "Name", "sequence")
                INNER JOIN public.countries country
                    ON country."Name" = seed."CountryName"
                   AND country."DeletedAt" IS NULL
                WHERE NOT EXISTS (
                    SELECT 1
                    FROM public.year existing
                    WHERE existing."CountryId" = country."Id"
                      AND (existing."Name" = seed."Name" OR existing."sequence" = seed."sequence")
                      AND existing."DeletedAt" IS NULL);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "year",
                schema: "public");
        }
    }
}
