using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VulnTracker.Infrastructure.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddUserSecurityStamp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UserSecurityStamps",
                columns: table => new
                {
                    KeycloakSubject = table.Column<string>(type: "text", nullable: false),
                    RoleVersion = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserSecurityStamps", x => x.KeycloakSubject);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserSecurityStamps");
        }
    }
}
