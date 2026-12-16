using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StackMedicAI.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class EnhanceApiTestingEngine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ErrorDetails",
                table: "ApiTestRuns",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExecutionStatus",
                table: "ApiTestRuns",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "LatencyMs",
                table: "ApiTestRuns",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "RequestMetadata",
                table: "ApiTestRuns",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResponseBody",
                table: "ApiTestRuns",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "QueryParameters",
                table: "ApiEndpoints",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RequestBody",
                table: "ApiEndpoints",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RequestHeaders",
                table: "ApiEndpoints",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ErrorDetails",
                table: "ApiTestRuns");

            migrationBuilder.DropColumn(
                name: "ExecutionStatus",
                table: "ApiTestRuns");

            migrationBuilder.DropColumn(
                name: "LatencyMs",
                table: "ApiTestRuns");

            migrationBuilder.DropColumn(
                name: "RequestMetadata",
                table: "ApiTestRuns");

            migrationBuilder.DropColumn(
                name: "ResponseBody",
                table: "ApiTestRuns");

            migrationBuilder.DropColumn(
                name: "QueryParameters",
                table: "ApiEndpoints");

            migrationBuilder.DropColumn(
                name: "RequestBody",
                table: "ApiEndpoints");

            migrationBuilder.DropColumn(
                name: "RequestHeaders",
                table: "ApiEndpoints");
        }
    }
}
