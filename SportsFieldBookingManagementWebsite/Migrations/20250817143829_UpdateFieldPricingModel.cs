using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportsFieldBookingManagementWebsite.Migrations
{
    /// <inheritdoc />
    public partial class UpdateFieldPricingModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "PricePerHour",
                table: "FieldTimeSlots",
                newName: "Price");

            migrationBuilder.RenameColumn(
                name: "PricePerHour",
                table: "Fields",
                newName: "Price");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Price",
                table: "FieldTimeSlots",
                newName: "PricePerHour");

            migrationBuilder.RenameColumn(
                name: "Price",
                table: "Fields",
                newName: "PricePerHour");
        }
    }
}
