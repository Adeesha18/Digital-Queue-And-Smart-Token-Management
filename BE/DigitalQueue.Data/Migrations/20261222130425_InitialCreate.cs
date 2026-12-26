using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DigitalQueue.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Services",
                columns: table => new
                {
                    ServiceId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DailyTokenLimit = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Services", x => x.ServiceId);
                    table.CheckConstraint("CK_Service_Limit", "DailyTokenLimit > 0");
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
                    Role = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.UserId);
                    table.CheckConstraint("CK_User_Role", "Role IN ('Customer','Staff','Admin')");
                });

            migrationBuilder.CreateTable(
                name: "Counters",
                columns: table => new
                {
                    CounterId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ServiceId = table.Column<long>(type: "bigint", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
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
                    ServiceId = table.Column<long>(type: "bigint", nullable: false),
                    DayOfWeek = table.Column<byte>(type: "tinyint", nullable: false),
                    IsOpen = table.Column<bool>(type: "bit", nullable: false)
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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
        }
    }
}
