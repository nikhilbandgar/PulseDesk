using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PulseDesk.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddSlaAlertTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "SlaBreachNotifiedAtUtc",
                table: "Tickets",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SlaWarningSentAtUtc",
                table: "Tickets",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_Status_SlaDueAtUtc",
                table: "Tickets",
                columns: new[] { "Status", "SlaDueAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tickets_Status_SlaDueAtUtc",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "SlaBreachNotifiedAtUtc",
                table: "Tickets");

            migrationBuilder.DropColumn(
                name: "SlaWarningSentAtUtc",
                table: "Tickets");
        }
    }
}
