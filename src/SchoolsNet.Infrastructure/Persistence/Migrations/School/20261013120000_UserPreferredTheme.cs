using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchoolsNet.Infrastructure.Persistence.Migrations.School
{
    /// <inheritdoc />
    public partial class UserPreferredTheme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PreferredTheme",
                schema: "public",
                table: "users",
                type: "character varying(8)",
                maxLength: 8,
                nullable: false,
                defaultValue: "light");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PreferredTheme",
                schema: "public",
                table: "users");
        }
    }
}
