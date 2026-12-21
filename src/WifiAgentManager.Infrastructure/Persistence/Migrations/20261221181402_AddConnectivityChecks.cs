using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WifiAgentManager.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddConnectivityChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConnectivityChecks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ConnectedSsid = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    GatewayAddress = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    IsGatewayReachable = table.Column<bool>(type: "bit", nullable: true),
                    IsDnsWorking = table.Column<bool>(type: "bit", nullable: true),
                    IsInternetAvailable = table.Column<bool>(type: "bit", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    CheckedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConnectivityChecks", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConnectivityChecks_CheckedAtUtc",
                table: "ConnectivityChecks",
                column: "CheckedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConnectivityChecks");
        }
    }
}
