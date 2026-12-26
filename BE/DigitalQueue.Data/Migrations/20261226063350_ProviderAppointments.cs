using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DigitalQueue.Data.Migrations
{
    /// <inheritdoc />
    public partial class ProviderAppointments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeOnly>(
                name: "AppointmentTime",
                table: "Tokens",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ProviderId",
                table: "Tokens",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_ProviderId_BookingDate_AppointmentTime",
                table: "Tokens",
                columns: new[] { "ProviderId", "BookingDate", "AppointmentTime" },
                unique: true,
                filter: "[ProviderId] IS NOT NULL AND [IsActiveBooking] = 1");

            migrationBuilder.AddForeignKey(
                name: "FK_Tokens_Counters_ProviderId",
                table: "Tokens",
                column: "ProviderId",
                principalTable: "Counters",
                principalColumn: "CounterId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tokens_Counters_ProviderId",
                table: "Tokens");

            migrationBuilder.DropIndex(
                name: "IX_Tokens_ProviderId_BookingDate_AppointmentTime",
                table: "Tokens");

            migrationBuilder.DropColumn(
                name: "AppointmentTime",
                table: "Tokens");

            migrationBuilder.DropColumn(
                name: "ProviderId",
                table: "Tokens");
        }
    }
}
