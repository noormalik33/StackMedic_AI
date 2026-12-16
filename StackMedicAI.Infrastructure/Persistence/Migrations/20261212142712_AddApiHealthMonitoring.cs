using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StackMedicAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddApiHealthMonitoring : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastMonitoredAt",
                table: "ApiEndpoints",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MonitoringEnabled",
                table: "ApiEndpoints",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MonitoringIntervalSeconds",
                table: "ApiEndpoints",
                type: "integer",
                nullable: false,
                defaultValue: 60);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastMonitoredAt",
                table: "ApiEndpoints");

            migrationBuilder.DropColumn(
                name: "MonitoringEnabled",
                table: "ApiEndpoints");

            migrationBuilder.DropColumn(
                name: "MonitoringIntervalSeconds",
                table: "ApiEndpoints");
        }
    }
}
