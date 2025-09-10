using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportsFieldBookingManagementWebsite.Migrations
{
    /// <inheritdoc />
    public partial class SimplifyAccessoryModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Brand",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "Color",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "Material",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "Model",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "Size",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "Weight",
                table: "Accessories");

            migrationBuilder.RenameColumn(
                name: "StockQuantity",
                table: "Accessories",
                newName: "Quantity");

            migrationBuilder.RenameColumn(
                name: "Price",
                table: "Accessories",
                newName: "RentalPrice");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "RentalPrice",
                table: "Accessories",
                newName: "Price");

            migrationBuilder.RenameColumn(
                name: "Quantity",
                table: "Accessories",
                newName: "StockQuantity");

            migrationBuilder.AddColumn<string>(
                name: "Brand",
                table: "Accessories",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Color",
                table: "Accessories",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Accessories",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "Accessories",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Accessories",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Material",
                table: "Accessories",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Model",
                table: "Accessories",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Size",
                table: "Accessories",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "Accessories",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<double>(
                name: "Weight",
                table: "Accessories",
                type: "float",
                nullable: true);
        }
    }
}
