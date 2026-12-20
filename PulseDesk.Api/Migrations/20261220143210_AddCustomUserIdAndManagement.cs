using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PulseDesk.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomUserIdAndManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAtUtc",
                table: "Users",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "EmployeeCode",
                table: "Users",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: true);
            migrationBuilder.Sql("""
                UPDATE Users
                SET EmployeeCode = CASE Role
                    WHEN 'Admin' THEN CONCAT('ADM-', RIGHT('000' + CAST(Id AS VARCHAR(10)), 3))
                    WHEN 'Engineer' THEN CONCAT('ENG-', RIGHT('000' + CAST(Id AS VARCHAR(10)), 3))
                    ELSE CONCAT('USR-', RIGHT('000' + CAST(Id AS VARCHAR(10)), 3))
                END
                WHERE EmployeeCode = '' OR EmployeeCode IS NULL;
            """);

            migrationBuilder.CreateIndex(
                name: "IX_Users_EmployeeCode",
                table: "Users",
                column: "EmployeeCode",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Users_EmployeeCode",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "CreatedAtUtc",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "EmployeeCode",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Users");
        }
    }
}
