using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinReport.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFcmToken : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTime>(
                name: "UploadedAt",
                table: "FinancialReports",
                type: "timestamp without time zone",
                nullable: true,
                defaultValueSql: "LOCALTIMESTAMP",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldDefaultValueSql: "LOCALTIMESTAMP");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ApprovedAt",
                table: "FinancialReports",
                type: "timestamp without time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "RefreshTokenExpiryTime",
                table: "AppUsers",
                type: "timestamp without time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FcmToken",
                table: "AppUsers",
                type: "text",
                nullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "AnalysisReports",
                type: "timestamp without time zone",
                nullable: true,
                defaultValueSql: "LOCALTIMESTAMP",
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true,
                oldDefaultValueSql: "LOCALTIMESTAMP");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FcmToken",
                table: "AppUsers");

            migrationBuilder.AlterColumn<DateTime>(
                name: "UploadedAt",
                table: "FinancialReports",
                type: "timestamp with time zone",
                nullable: true,
                defaultValueSql: "LOCALTIMESTAMP",
                oldClrType: typeof(DateTime),
                oldType: "timestamp without time zone",
                oldNullable: true,
                oldDefaultValueSql: "LOCALTIMESTAMP");

            migrationBuilder.AlterColumn<DateTime>(
                name: "ApprovedAt",
                table: "FinancialReports",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp without time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "RefreshTokenExpiryTime",
                table: "AppUsers",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp without time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "AnalysisReports",
                type: "timestamp with time zone",
                nullable: true,
                defaultValueSql: "LOCALTIMESTAMP",
                oldClrType: typeof(DateTime),
                oldType: "timestamp without time zone",
                oldNullable: true,
                oldDefaultValueSql: "LOCALTIMESTAMP");
        }
    }
}
