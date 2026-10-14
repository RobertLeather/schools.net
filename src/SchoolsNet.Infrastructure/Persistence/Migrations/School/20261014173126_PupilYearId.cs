using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolsNet.Infrastructure.Persistence.Migrations.School
{
    /// <inheritdoc />
    public partial class PupilYearId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "YearGroup",
                schema: "public",
                table: "pupils");

            migrationBuilder.AddColumn<Guid>(
                name: "YearId",
                schema: "public",
                table: "pupils",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "YearId",
                schema: "public",
                table: "pupils");

            migrationBuilder.AddColumn<string>(
                name: "YearGroup",
                schema: "public",
                table: "pupils",
                type: "character varying(32)",
                maxLength: 32,
                nullable: true);
        }
    }
}
