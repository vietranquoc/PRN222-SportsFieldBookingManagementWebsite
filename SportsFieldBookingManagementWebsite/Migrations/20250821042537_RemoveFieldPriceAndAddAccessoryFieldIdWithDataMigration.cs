using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportsFieldBookingManagementWebsite.Migrations
{
    /// <inheritdoc />
    public partial class RemoveFieldPriceAndAddAccessoryFieldIdWithDataMigration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Step 1: Remove Field.Price column
            migrationBuilder.DropColumn(
                name: "Price",
                table: "Fields");

            migrationBuilder.DropColumn(
                name: "CreatedDate",
                table: "Bookings");

            // Step 2: Add FieldId column as nullable first
            migrationBuilder.AddColumn<int>(
                name: "FieldId",
                table: "Accessories",
                type: "int",
                nullable: true);

            // Step 3: Data migration - Assign accessories to first available field for each owner
            migrationBuilder.Sql(@"
                UPDATE a 
                SET FieldId = (
                    SELECT TOP 1 f.FieldId 
                    FROM Fields f 
                    WHERE f.IsActive = 1 
                    ORDER BY f.FieldId
                )
                FROM Accessories a 
                WHERE a.FieldId IS NULL 
                AND EXISTS (SELECT 1 FROM Fields WHERE IsActive = 1)
            ");

            // Step 4: Delete orphaned accessories if no fields exist
            migrationBuilder.Sql(@"
                DELETE FROM Accessories 
                WHERE FieldId IS NULL
            ");

            // Step 5: Make FieldId non-nullable
            migrationBuilder.AlterColumn<int>(
                name: "FieldId",
                table: "Accessories",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            // Step 6: Create index and foreign key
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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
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

            migrationBuilder.AddColumn<decimal>(
                name: "Price",
                table: "Fields",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedDate",
                table: "Bookings",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));
        }
    }
}
