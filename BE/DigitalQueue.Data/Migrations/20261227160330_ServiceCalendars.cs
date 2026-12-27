using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DigitalQueue.Data.Migrations
{
    /// <inheritdoc />
    public partial class ServiceCalendars : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DisplayToken",
                table: "Tokens",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IssuedOrganizationName",
                table: "Tokens",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IssuedServiceName",
                table: "Tokens",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Breaks",
                table: "ServiceSchedule",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "Closes",
                table: "ServiceSchedule",
                type: "time",
                nullable: false,
                defaultValue: new TimeOnly(17, 0));

            migrationBuilder.AddColumn<TimeOnly>(
                name: "Opens",
                table: "ServiceSchedule",
                type: "time",
                nullable: false,
                defaultValue: new TimeOnly(9, 0));

            migrationBuilder.AddColumn<bool>(
                name: "Appointments",
                table: "Services",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "Services",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Prefix",
                table: "Services",
                type: "nvarchar(12)",
                maxLength: 12,
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "Version",
                table: "Services",
                type: "rowversion",
                rowVersion: true,
                nullable: false);

            migrationBuilder.AddColumn<string>(
                name: "Address",
                table: "ServiceProviders",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AdvanceDays",
                table: "ServiceProviders",
                type: "int",
                nullable: false,
                defaultValue: 15);

            migrationBuilder.AddColumn<bool>(
                name: "Appointments",
                table: "ServiceProviders",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "Closes",
                table: "ServiceProviders",
                type: "time",
                nullable: false,
                defaultValue: new TimeOnly(17, 0));

            migrationBuilder.AddColumn<int>(
                name: "DefaultMinutes",
                table: "ServiceProviders",
                type: "int",
                nullable: false,
                defaultValue: 10);

            migrationBuilder.AddColumn<string>(
                name: "Email",
                table: "ServiceProviders",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Holidays",
                table: "ServiceProviders",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<TimeOnly>(
                name: "Opens",
                table: "ServiceProviders",
                type: "time",
                nullable: false,
                defaultValue: new TimeOnly(9, 0));

            migrationBuilder.AddColumn<int>(
                name: "Padding",
                table: "ServiceProviders",
                type: "int",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<string>(
                name: "Phone",
                table: "ServiceProviders",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Prefix",
                table: "ServiceProviders",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "TimeZoneId",
                table: "ServiceProviders",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "Version",
                table: "ServiceProviders",
                type: "rowversion",
                rowVersion: true,
                nullable: false);

            migrationBuilder.AddColumn<string>(
                name: "Breaks",
                table: "Counters",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "Closes",
                table: "Counters",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Offline",
                table: "Counters",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "Opens",
                table: "Counters",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "Version",
                table: "Counters",
                type: "rowversion",
                rowVersion: true,
                nullable: false);

            migrationBuilder.Sql("""
                UPDATE ServiceSchedule SET Breaks = '[]';
                UPDATE Counters SET Breaks = '[]';
                UPDATE t SET IssuedServiceName = s.Name, IssuedOrganizationName = p.Name
                FROM Tokens t JOIN Services s ON t.ServiceId = s.ServiceId
                LEFT JOIN ServiceProviders p ON p.ServiceProviderId = s.ServiceProviderId;
                """);

            migrationBuilder.CreateTable(
                name: "ConfigurationHistory",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ActorId = table.Column<long>(type: "bigint", nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Resource = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Before = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    After = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfigurationHistory", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Services_Prefix",
                table: "Services",
                column: "Prefix",
                unique: true,
                filter: "[Prefix] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfigurationHistory");

            migrationBuilder.DropIndex(
                name: "IX_Services_Prefix",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "DisplayToken",
                table: "Tokens");

            migrationBuilder.DropColumn(
                name: "IssuedOrganizationName",
                table: "Tokens");

            migrationBuilder.DropColumn(
                name: "IssuedServiceName",
                table: "Tokens");

            migrationBuilder.DropColumn(
                name: "Breaks",
                table: "ServiceSchedule");

            migrationBuilder.DropColumn(
                name: "Closes",
                table: "ServiceSchedule");

            migrationBuilder.DropColumn(
                name: "Opens",
                table: "ServiceSchedule");

            migrationBuilder.DropColumn(
                name: "Appointments",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "Prefix",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "Address",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "AdvanceDays",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "Appointments",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "Closes",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "DefaultMinutes",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "Email",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "Holidays",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "Opens",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "Padding",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "Phone",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "Prefix",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "TimeZoneId",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "ServiceProviders");

            migrationBuilder.DropColumn(
                name: "Breaks",
                table: "Counters");

            migrationBuilder.DropColumn(
                name: "Closes",
                table: "Counters");

            migrationBuilder.DropColumn(
                name: "Offline",
                table: "Counters");

            migrationBuilder.DropColumn(
                name: "Opens",
                table: "Counters");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "Counters");
        }
    }
}
