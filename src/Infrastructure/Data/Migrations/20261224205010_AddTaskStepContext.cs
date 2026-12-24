using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FocusPocuss.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskStepContext : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "NextActionUpdatedAtUtc",
                table: "TaskItems",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResumeNote",
                table: "TaskItems",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Revision",
                table: "TaskItems",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "WorkUrl",
                table: "TaskItems",
                type: "character varying(2048)",
                maxLength: 2048,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NextActionUpdatedAtUtc",
                table: "TaskItems");

            migrationBuilder.DropColumn(
                name: "ResumeNote",
                table: "TaskItems");

            migrationBuilder.DropColumn(
                name: "Revision",
                table: "TaskItems");

            migrationBuilder.DropColumn(
                name: "WorkUrl",
                table: "TaskItems");
        }
    }
}
