using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EAOS.Infrastructure.AppConfiguration.Migrations
{
    /// <inheritdoc />
    public partial class AdminExperienceThemeSelection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AllowTenantThemeSelection",
                schema: "saas",
                table: "AdminExperienceApplicationPolicy",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AllowTenantThemeSelection",
                schema: "saas",
                table: "AdminExperienceApplicationPolicy");
        }
    }
}
