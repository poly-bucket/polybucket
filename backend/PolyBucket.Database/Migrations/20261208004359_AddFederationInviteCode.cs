using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PolyBucket.Database.Migrations
{
    /// <inheritdoc />
    public partial class AddFederationInviteCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FederationInviteCode",
                table: "SystemSetups",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FederationInviteCode",
                table: "SystemSetups");
        }
    }
}
