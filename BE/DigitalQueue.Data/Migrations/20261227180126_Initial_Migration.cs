using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DigitalQueue.Data.Migrations
{
    /// <inheritdoc />
    public partial class Initial_Migration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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

            migrationBuilder.CreateTable(
                name: "ServiceProviders",
                columns: table => new
                {
                    ServiceProviderId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Address = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Email = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TimeZoneId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AdvanceDays = table.Column<int>(type: "int", nullable: false),
                    Padding = table.Column<int>(type: "int", nullable: false),
                    Prefix = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Appointments = table.Column<bool>(type: "bit", nullable: false),
                    Opens = table.Column<TimeOnly>(type: "time", nullable: false),
                    Closes = table.Column<TimeOnly>(type: "time", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceProviders", x => x.ServiceProviderId);
                });

            migrationBuilder.CreateTable(
                name: "OrganizationHolidays",
                columns: table => new
                {
                    OrganizationHolidayId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ServiceProviderId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationHolidays", x => x.OrganizationHolidayId);
                    table.ForeignKey(
                        name: "FK_OrganizationHolidays_ServiceProviders_ServiceProviderId",
                        column: x => x.ServiceProviderId,
                        principalTable: "ServiceProviders",
                        principalColumn: "ServiceProviderId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "OrganizationWorkingDays",
                columns: table => new
                {
                    OrganizationWorkingDayId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ServiceProviderId = table.Column<long>(type: "bigint", nullable: false),
                    DayOfWeek = table.Column<byte>(type: "tinyint", nullable: false),
                    IsOpen = table.Column<bool>(type: "bit", nullable: false),
                    Opens = table.Column<TimeOnly>(type: "time", nullable: false),
                    Closes = table.Column<TimeOnly>(type: "time", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationWorkingDays", x => x.OrganizationWorkingDayId);
                    table.CheckConstraint("CK_OrganizationWorkingDay_Day", "DayOfWeek <= 6");
                    table.CheckConstraint("CK_OrganizationWorkingDay_Hours", "Opens < Closes");
                    table.ForeignKey(
                        name: "FK_OrganizationWorkingDays_ServiceProviders_ServiceProviderId",
                        column: x => x.ServiceProviderId,
                        principalTable: "ServiceProviders",
                        principalColumn: "ServiceProviderId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Services",
                columns: table => new
                {
                    ServiceId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Prefix = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: true),
                    Appointments = table.Column<bool>(type: "bit", nullable: false),
                    InheritOrganizationHours = table.Column<bool>(type: "bit", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ServiceProviderId = table.Column<long>(type: "bigint", nullable: true),
                    Code = table.Column<string>(type: "varchar(32)", unicode: false, maxLength: 32, nullable: true),
                    EstimatedDurationMinutes = table.Column<int>(type: "int", nullable: false),
                    DailyTokenLimit = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Services", x => x.ServiceId);
                    table.CheckConstraint("CK_Service_Duration", "EstimatedDurationMinutes > 0");
                    table.CheckConstraint("CK_Service_Limit", "DailyTokenLimit > 0");
                    table.ForeignKey(
                        name: "FK_Services_ServiceProviders_ServiceProviderId",
                        column: x => x.ServiceProviderId,
                        principalTable: "ServiceProviders",
                        principalColumn: "ServiceProviderId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    UserId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    ServiceProviderId = table.Column<long>(type: "bigint", nullable: true),
                    Role = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.UserId);
                    table.CheckConstraint("CK_User_Role", "Role IN ('Customer','Staff','Admin')");
                    table.ForeignKey(
                        name: "FK_Users_ServiceProviders_ServiceProviderId",
                        column: x => x.ServiceProviderId,
                        principalTable: "ServiceProviders",
                        principalColumn: "ServiceProviderId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Counters",
                columns: table => new
                {
                    CounterId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Offline = table.Column<bool>(type: "bit", nullable: false),
                    Opens = table.Column<TimeOnly>(type: "time", nullable: true),
                    Closes = table.Column<TimeOnly>(type: "time", nullable: true),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    ServiceId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Breaks = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Counters", x => x.CounterId);
                    table.ForeignKey(
                        name: "FK_Counters_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "ServiceId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ServiceSchedule",
                columns: table => new
                {
                    ScheduleId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Opens = table.Column<TimeOnly>(type: "time", nullable: false),
                    Closes = table.Column<TimeOnly>(type: "time", nullable: false),
                    ServiceId = table.Column<long>(type: "bigint", nullable: false),
                    DayOfWeek = table.Column<byte>(type: "tinyint", nullable: false),
                    IsOpen = table.Column<bool>(type: "bit", nullable: false),
                    Breaks = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceSchedule", x => x.ScheduleId);
                    table.CheckConstraint("CK_ServiceSchedule_Day", "DayOfWeek <= 6");
                    table.ForeignKey(
                        name: "FK_ServiceSchedule_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "ServiceId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TokenSequence",
                columns: table => new
                {
                    ServiceId = table.Column<long>(type: "bigint", nullable: false),
                    BookingDate = table.Column<DateOnly>(type: "date", nullable: false),
                    LastTokenNumber = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TokenSequence", x => new { x.ServiceId, x.BookingDate });
                    table.CheckConstraint("CK_TokenSequence_Sequence", "LastTokenNumber >= 0");
                    table.ForeignKey(
                        name: "FK_TokenSequence_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "ServiceId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StaffCounterAssignments",
                columns: table => new
                {
                    StaffUserId = table.Column<long>(type: "bigint", nullable: false),
                    CounterId = table.Column<long>(type: "bigint", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    AssignedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StaffCounterAssignments", x => new { x.StaffUserId, x.CounterId });
                    table.ForeignKey(
                        name: "FK_StaffCounterAssignments_Counters_CounterId",
                        column: x => x.CounterId,
                        principalTable: "Counters",
                        principalColumn: "CounterId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StaffCounterAssignments_Users_StaffUserId",
                        column: x => x.StaffUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Tokens",
                columns: table => new
                {
                    TokenId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DisplayToken = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IssuedServiceName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IssuedOrganizationName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProviderId = table.Column<long>(type: "bigint", nullable: true),
                    AppointmentTime = table.Column<TimeOnly>(type: "time", nullable: true),
                    UserId = table.Column<long>(type: "bigint", nullable: false),
                    ServiceId = table.Column<long>(type: "bigint", nullable: false),
                    CounterId = table.Column<long>(type: "bigint", nullable: true),
                    BookingDate = table.Column<DateOnly>(type: "date", nullable: false),
                    TokenNumber = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    IsActiveBooking = table.Column<bool>(type: "bit", nullable: false),
                    OccupiesCounter = table.Column<bool>(type: "bit", nullable: false),
                    IssuedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CalledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tokens", x => x.TokenId);
                    table.CheckConstraint("CK_Token_Active", "(IsActiveBooking=1 AND Status IN ('Booked','Waiting','Called','InService')) OR (IsActiveBooking=0 AND Status IN ('Completed','Cancelled','Skipped'))");
                    table.CheckConstraint("CK_Token_Busy", "(OccupiesCounter=1 AND Status IN ('Called','InService') AND CounterId IS NOT NULL) OR (OccupiesCounter=0 AND Status NOT IN ('Called','InService'))");
                    table.CheckConstraint("CK_Token_Number", "TokenNumber > 0");
                    table.CheckConstraint("CK_Token_Times", "CalledAtUtc >= IssuedAtUtc AND StartedAtUtc >= CalledAtUtc AND CompletedAtUtc >= StartedAtUtc");
                    table.ForeignKey(
                        name: "FK_Tokens_Counters_CounterId",
                        column: x => x.CounterId,
                        principalTable: "Counters",
                        principalColumn: "CounterId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Tokens_Counters_ProviderId",
                        column: x => x.ProviderId,
                        principalTable: "Counters",
                        principalColumn: "CounterId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Tokens_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "ServiceId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Tokens_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QueueHistory",
                columns: table => new
                {
                    HistoryId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TokenId = table.Column<long>(type: "bigint", nullable: false),
                    OldStatus = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: true),
                    NewStatus = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    ChangedByUserId = table.Column<long>(type: "bigint", nullable: true),
                    ActorType = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    CounterId = table.Column<long>(type: "bigint", nullable: true),
                    ChangedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QueueHistory", x => x.HistoryId);
                    table.CheckConstraint("CK_QueueHistory_Actor", "(ActorType='System' AND ChangedByUserId IS NULL) OR (ActorType='User' AND ChangedByUserId IS NOT NULL)");
                    table.CheckConstraint("CK_QueueHistory_Skip", "NewStatus <> 'Skipped' OR (Reason IS NOT NULL AND LEN(Reason)>0)");
                    table.CheckConstraint("CK_QueueHistory_States", "OldStatus IN ('Booked','Waiting','Called','InService','Completed','Cancelled','Skipped') AND NewStatus IN ('Booked','Waiting','Called','InService','Completed','Cancelled','Skipped')");
                    table.ForeignKey(
                        name: "FK_QueueHistory_Counters_CounterId",
                        column: x => x.CounterId,
                        principalTable: "Counters",
                        principalColumn: "CounterId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QueueHistory_Tokens_TokenId",
                        column: x => x.TokenId,
                        principalTable: "Tokens",
                        principalColumn: "TokenId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_QueueHistory_Users_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Counters_ServiceId",
                table: "Counters",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationHolidays_ServiceProviderId_Date",
                table: "OrganizationHolidays",
                columns: new[] { "ServiceProviderId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationWorkingDays_ServiceProviderId_DayOfWeek",
                table: "OrganizationWorkingDays",
                columns: new[] { "ServiceProviderId", "DayOfWeek" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QueueHistory_ChangedByUserId",
                table: "QueueHistory",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_QueueHistory_CounterId",
                table: "QueueHistory",
                column: "CounterId");

            migrationBuilder.CreateIndex(
                name: "IX_QueueHistory_TokenId_ChangedAtUtc_HistoryId",
                table: "QueueHistory",
                columns: new[] { "TokenId", "ChangedAtUtc", "HistoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceProviders_Name",
                table: "ServiceProviders",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Services_Prefix",
                table: "Services",
                column: "Prefix",
                unique: true,
                filter: "[Prefix] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Services_ServiceProviderId_Code",
                table: "Services",
                columns: new[] { "ServiceProviderId", "Code" },
                unique: true,
                filter: "[ServiceProviderId] IS NOT NULL AND [Code] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceSchedule_ServiceId_DayOfWeek",
                table: "ServiceSchedule",
                columns: new[] { "ServiceId", "DayOfWeek" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StaffCounterAssignments_CounterId",
                table: "StaffCounterAssignments",
                column: "CounterId");

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_CounterId",
                table: "Tokens",
                column: "CounterId",
                unique: true,
                filter: "[OccupiesCounter] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_ProviderId_BookingDate_AppointmentTime",
                table: "Tokens",
                columns: new[] { "ProviderId", "BookingDate", "AppointmentTime" },
                unique: true,
                filter: "[ProviderId] IS NOT NULL AND [IsActiveBooking] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_ServiceId_BookingDate_Status_TokenNumber",
                table: "Tokens",
                columns: new[] { "ServiceId", "BookingDate", "Status", "TokenNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_ServiceId_BookingDate_TokenNumber",
                table: "Tokens",
                columns: new[] { "ServiceId", "BookingDate", "TokenNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_UserId_BookingDate_TokenNumber",
                table: "Tokens",
                columns: new[] { "UserId", "BookingDate", "TokenNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_Tokens_UserId_ServiceId_BookingDate",
                table: "Tokens",
                columns: new[] { "UserId", "ServiceId", "BookingDate" },
                unique: true,
                filter: "[IsActiveBooking] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_ServiceProviderId",
                table: "Users",
                column: "ServiceProviderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfigurationHistory");

            migrationBuilder.DropTable(
                name: "OrganizationHolidays");

            migrationBuilder.DropTable(
                name: "OrganizationWorkingDays");

            migrationBuilder.DropTable(
                name: "QueueHistory");

            migrationBuilder.DropTable(
                name: "ServiceSchedule");

            migrationBuilder.DropTable(
                name: "StaffCounterAssignments");

            migrationBuilder.DropTable(
                name: "TokenSequence");

            migrationBuilder.DropTable(
                name: "Tokens");

            migrationBuilder.DropTable(
                name: "Counters");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "Services");

            migrationBuilder.DropTable(
                name: "ServiceProviders");
        }
    }
}
