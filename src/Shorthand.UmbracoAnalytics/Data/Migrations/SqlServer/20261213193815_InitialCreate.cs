using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shorthand.UmbracoAnalytics.Data.Migrations.SqlServer;

/// <inheritdoc />
public partial class _20261213193815_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "shorthandAnalyticsSalt",
            columns: table => new
            {
                Day = table.Column<DateOnly>(type: "date", nullable: false),
                Value = table.Column<byte[]>(type: "varbinary(32)", maxLength: 32, nullable: false),
                CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_shorthandAnalyticsSalt", x => x.Day);
            });

        migrationBuilder.CreateTable(
            name: "shorthandAnalyticsSession",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                VisitorHash = table.Column<long>(type: "bigint", nullable: false),
                Day = table.Column<DateOnly>(type: "date", nullable: false),
                StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                LastSeenAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                DurationSeconds = table.Column<int>(type: "int", nullable: false),
                EntryPath = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                ExitPath = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                PageviewCount = table.Column<int>(type: "int", nullable: false),
                ReferrerSource = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                Country = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: true),
                Device = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                Browser = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                OperatingSystem = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_shorthandAnalyticsSession", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "shorthandAnalyticsPageview",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                SessionId = table.Column<long>(type: "bigint", nullable: false),
                VisitorHash = table.Column<long>(type: "bigint", nullable: false),
                Day = table.Column<DateOnly>(type: "date", nullable: false),
                Timestamp = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                Path = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                ContentKey = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                EngagedMilliseconds = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_shorthandAnalyticsPageview", x => x.Id);
                table.ForeignKey(
                    name: "FK_shorthandAnalyticsPageview_shorthandAnalyticsSession_SessionId",
                    column: x => x.SessionId,
                    principalTable: "shorthandAnalyticsSession",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_shorthandAnalyticsPageview_ContentKey_Day",
            table: "shorthandAnalyticsPageview",
            columns: new[] { "ContentKey", "Day" });

        migrationBuilder.CreateIndex(
            name: "IX_shorthandAnalyticsPageview_Day_VisitorHash",
            table: "shorthandAnalyticsPageview",
            columns: new[] { "Day", "VisitorHash" });

        migrationBuilder.CreateIndex(
            name: "IX_shorthandAnalyticsPageview_Path_Day",
            table: "shorthandAnalyticsPageview",
            columns: new[] { "Path", "Day" });

        migrationBuilder.CreateIndex(
            name: "IX_shorthandAnalyticsPageview_SessionId_Timestamp",
            table: "shorthandAnalyticsPageview",
            columns: new[] { "SessionId", "Timestamp" });

        migrationBuilder.CreateIndex(
            name: "IX_shorthandAnalyticsSession_Day",
            table: "shorthandAnalyticsSession",
            column: "Day");

        migrationBuilder.CreateIndex(
            name: "IX_shorthandAnalyticsSession_VisitorHash_LastSeenAt",
            table: "shorthandAnalyticsSession",
            columns: new[] { "VisitorHash", "LastSeenAt" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "shorthandAnalyticsPageview");

        migrationBuilder.DropTable(
            name: "shorthandAnalyticsSalt");

        migrationBuilder.DropTable(
            name: "shorthandAnalyticsSession");
    }
}
