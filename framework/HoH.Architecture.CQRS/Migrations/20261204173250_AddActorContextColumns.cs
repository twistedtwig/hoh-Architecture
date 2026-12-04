using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HoH.Architecture.CQRS.Migrations
{
    /// <inheritdoc />
    public partial class AddActorContextColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AccountId",
                table: "CommandQueryExecutionLogs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ActorId",
                table: "CommandQueryExecutionLogs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ActorType",
                table: "CommandQueryExecutionLogs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CorrelationId",
                table: "CommandQueryExecutionLogs",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AccountId",
                table: "CommandQueryExecutionLogs");

            migrationBuilder.DropColumn(
                name: "ActorId",
                table: "CommandQueryExecutionLogs");

            migrationBuilder.DropColumn(
                name: "ActorType",
                table: "CommandQueryExecutionLogs");

            migrationBuilder.DropColumn(
                name: "CorrelationId",
                table: "CommandQueryExecutionLogs");
        }
    }
}
