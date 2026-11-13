using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Datatrace.Backend.Migrations
{
    /// <inheritdoc />
    public partial class InitialSqlite : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TaskTelemetry",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    TaskId = table.Column<string>(type: "TEXT", nullable: false),
                    ClusterNode = table.Column<string>(type: "TEXT", nullable: false),
                    Namespace = table.Column<string>(type: "TEXT", nullable: false),
                    ContainerImage = table.Column<string>(type: "TEXT", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ExecutionTimeSeconds = table.Column<double>(type: "REAL", nullable: false),
                    CpuLimitVCpu = table.Column<double>(type: "REAL", nullable: false),
                    CpuUsagePct = table.Column<double>(type: "REAL", nullable: false),
                    RamLimitMb = table.Column<double>(type: "REAL", nullable: false),
                    RamUsageMb = table.Column<double>(type: "REAL", nullable: false),
                    RamUsagePct = table.Column<double>(type: "REAL", nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    ExitCode = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskTelemetry", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TaskTelemetry");
        }
    }
}
