using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SportsFieldBookingManagementWebsite.Migrations
{
    /// <inheritdoc />
    public partial class AddAccessoryProperties : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Username",
                table: "Users",
                newName: "UserName");

            migrationBuilder.AddColumn<string>(
                name: "OwnerResponse",
                table: "Reviews",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResponseDate",
                table: "Reviews",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsReported",
                table: "CommunityPosts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "CommunityPosts",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "CommunityComments",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OwnerResponse",
                table: "Reviews");

            migrationBuilder.DropColumn(
                name: "ResponseDate",
                table: "Reviews");

            migrationBuilder.DropColumn(
                name: "IsReported",
                table: "CommunityPosts");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "CommunityPosts");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "CommunityComments");

            migrationBuilder.DropColumn(
                name: "Brand",
                table: "Accessories");

            migrationBuilder.DropColumn(
                name: "Color",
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
                name: "UserName",
                table: "Users",
                newName: "Username");
        }
    }
}
