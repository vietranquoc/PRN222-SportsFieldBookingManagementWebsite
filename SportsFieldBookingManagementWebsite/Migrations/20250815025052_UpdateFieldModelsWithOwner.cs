using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportsFieldBookingManagementWebsite.Migrations
{
    /// <inheritdoc />
    public partial class UpdateFieldModelsWithOwner : Migration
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
                name: "Condition",
                table: "Promotions");

            migrationBuilder.DropColumn(
                name: "FieldId",
                table: "Accessories");

            migrationBuilder.RenameColumn(
                name: "DiscountRate",
                table: "Promotions",
                newName: "DiscountPercentage");

            migrationBuilder.RenameColumn(
                name: "Type",
                table: "Fields",
                newName: "SurfaceType");

            migrationBuilder.RenameColumn(
                name: "QuantityAvailable",
                table: "Accessories",
                newName: "StockQuantity");

            migrationBuilder.AlterColumn<DateTime>(
                name: "StartDate",
                table: "Promotions",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AlterColumn<DateTime>(
                name: "EndDate",
                table: "Promotions",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateOnly),
                oldType: "date");

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "Promotions",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "CurrentUsage",
                table: "Promotions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Promotions",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Promotions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MaxUsage",
                table: "Promotions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "FieldId",
                table: "MaintenanceCosts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Capacity",
                table: "Fields",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Fields",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "Fields",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Fields",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Accessories",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50);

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

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceCosts_FieldId",
                table: "MaintenanceCosts",
                column: "FieldId");

            migrationBuilder.AddForeignKey(
                name: "FK_MaintenanceCosts_Fields_FieldId",
                table: "MaintenanceCosts",
                column: "FieldId",
                principalTable: "Fields",
                principalColumn: "FieldId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MaintenanceCosts_Fields_FieldId",
                table: "MaintenanceCosts");

            migrationBuilder.DropIndex(
                name: "IX_MaintenanceCosts_FieldId",
                table: "MaintenanceCosts");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "Promotions");

            migrationBuilder.DropColumn(
                name: "CurrentUsage",
                table: "Promotions");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Promotions");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Promotions");

            migrationBuilder.DropColumn(
                name: "MaxUsage",
                table: "Promotions");

            migrationBuilder.DropColumn(
                name: "FieldId",
                table: "MaintenanceCosts");

            migrationBuilder.DropColumn(
                name: "Capacity",
                table: "Fields");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Fields");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "Fields");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Fields");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Accessories");

            migrationBuilder.RenameColumn(
                name: "DiscountPercentage",
                table: "Promotions",
                newName: "DiscountRate");

            migrationBuilder.RenameColumn(
                name: "SurfaceType",
                table: "Fields",
                newName: "Type");

            migrationBuilder.RenameColumn(
                name: "StockQuantity",
                table: "Accessories",
                newName: "QuantityAvailable");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "StartDate",
                table: "Promotions",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AlterColumn<DateOnly>(
                name: "EndDate",
                table: "Promotions",
                type: "date",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2");

            migrationBuilder.AddColumn<string>(
                name: "Condition",
                table: "Promotions",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Accessories",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(100)",
                oldMaxLength: 100);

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
