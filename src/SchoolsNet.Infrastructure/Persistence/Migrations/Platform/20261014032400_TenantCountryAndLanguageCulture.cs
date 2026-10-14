using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolsNet.Infrastructure.Persistence.Migrations.Platform
{
    /// <inheritdoc />
    public partial class TenantCountryAndLanguageCulture : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CountryId",
                schema: "public",
                table: "tenants",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CultureCode",
                schema: "public",
                table: "language",
                type: "character varying(8)",
                maxLength: 8,
                nullable: false,
                defaultValue: "");

            migrationBuilder.Sql("""
                UPDATE public.language
                SET "CultureCode" = CASE "Name"
                    WHEN 'English' THEN 'en'
                    WHEN 'Saesneg' THEN 'en'
                    WHEN 'Cymraeg' THEN 'cy'
                    WHEN 'Español' THEN 'es'
                    WHEN 'Български' THEN 'bg'
                    WHEN 'Английски' THEN 'en'
                    ELSE NULL
                END;

                UPDATE public.tenants tenant
                SET "CountryId" = country."Id"
                FROM public.countries country
                WHERE tenant."CountryId" IS NULL
                  AND country."Name" = CASE lower(tenant."DefaultLanguage")
                    WHEN 'cy' THEN 'Cymru'
                    WHEN 'es' THEN 'España'
                    WHEN 'bg' THEN 'България'
                    ELSE 'England'
                  END
                  AND country."DeletedAt" IS NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_tenants_CountryId",
                schema: "public",
                table: "tenants",
                column: "CountryId");

            migrationBuilder.AddForeignKey(
                name: "FK_tenants_countries_CountryId",
                schema: "public",
                table: "tenants",
                column: "CountryId",
                principalSchema: "public",
                principalTable: "countries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_tenants_countries_CountryId",
                schema: "public",
                table: "tenants");

            migrationBuilder.DropIndex(
                name: "IX_tenants_CountryId",
                schema: "public",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "CountryId",
                schema: "public",
                table: "tenants");

            migrationBuilder.DropColumn(
                name: "CultureCode",
                schema: "public",
                table: "language");
        }
    }
}
