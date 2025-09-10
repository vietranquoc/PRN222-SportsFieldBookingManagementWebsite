using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportsFieldBookingManagementWebsite.Migrations
{
    /// <inheritdoc />
    public partial class UpdateAccessoryToManyToMany : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Accessories_Fields_FieldId",
                table: "Accessories");

            migrationBuilder.DropIndex(
                name: "IX_Accessories_FieldId",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "FieldId",
                table: "Accessories");

            migrationBuilder.RenameColumn(
                name: "Quantity",
                table: "Accessories",
                newName: "TotalQuantity");

            migrationBuilder.CreateTable(
                name: "FieldAccessories",
                columns: table => new
                {
                    FieldAccessoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FieldId = table.Column<int>(type: "int", nullable: false),
                    AccessoryId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FieldAccessories", x => x.FieldAccessoryId);
                    table.ForeignKey(
                        name: "FK_FieldAccessories_Accessories_AccessoryId",
                        column: x => x.AccessoryId,
                        principalTable: "Accessories",
                        principalColumn: "AccessoryId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FieldAccessories_Fields_FieldId",
                        column: x => x.FieldId,
                        principalTable: "Fields",
                        principalColumn: "FieldId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FieldAccessories_AccessoryId",
                table: "FieldAccessories",
                column: "AccessoryId");

            migrationBuilder.CreateIndex(
                name: "IX_FieldAccessories_FieldId_AccessoryId",
                table: "FieldAccessories",
                columns: new[] { "FieldId", "AccessoryId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FieldAccessories");

            migrationBuilder.RenameColumn(
                name: "TotalQuantity",
                table: "Accessories",
                newName: "Quantity");

            migrationBuilder.AddColumn<int>(
                name: "FieldId",
                table: "Accessories",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_Accessories_FieldId",
                table: "Accessories",
                column: "FieldId");

            migrationBuilder.AddForeignKey(
                name: "FK_Accessories_Fields_FieldId",
                table: "Accessories",
                column: "FieldId",
                principalTable: "Fields",
                principalColumn: "FieldId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
