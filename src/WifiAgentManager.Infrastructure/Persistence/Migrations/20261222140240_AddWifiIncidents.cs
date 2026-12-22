using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WifiAgentManager.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWifiIncidents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WifiIncidents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    InitialSsid = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    LastSsid = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastObservedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FailureCount = table.Column<int>(type: "int", nullable: false),
                    IsResolved = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WifiIncidents", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WifiIncidents_IsResolved",
                table: "WifiIncidents",
                column: "IsResolved");

            migrationBuilder.CreateIndex(
                name: "IX_WifiIncidents_StartedAtUtc",
                table: "WifiIncidents",
                column: "StartedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WifiIncidents");
        }
    }
}
