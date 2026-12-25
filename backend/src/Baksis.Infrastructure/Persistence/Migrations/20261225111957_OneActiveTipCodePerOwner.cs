using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Baksis.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OneActiveTipCodePerOwner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TipCodes_OwnerType_OwnerId",
                table: "TipCodes");

            migrationBuilder.CreateIndex(
                name: "IX_TipCodes_OwnerType_OwnerId",
                table: "TipCodes",
                columns: new[] { "OwnerType", "OwnerId" },
                unique: true,
                filter: "\"IsActive\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TipCodes_OwnerType_OwnerId",
                table: "TipCodes");

            migrationBuilder.CreateIndex(
                name: "IX_TipCodes_OwnerType_OwnerId",
                table: "TipCodes",
                columns: new[] { "OwnerType", "OwnerId" });
        }
    }
}
