using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shorthand.UmbracoAnalytics.Data.Migrations.SqlServer;

/// <inheritdoc />
public partial class _20261222121737_AddPageviewStatusCode : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "StatusCode",
            table: "shorthandAnalyticsPageview",
            type: "int",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "StatusCode",
            table: "shorthandAnalyticsPageview");
    }
}
