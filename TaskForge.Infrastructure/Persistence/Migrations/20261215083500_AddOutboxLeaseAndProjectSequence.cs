using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskForge.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOutboxLeaseAndProjectSequence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "NextTaskNumber",
                table: "Projects",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<string>(
                name: "Owner",
                table: "OutboxMessages",
                type: "TEXT",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ProcessingOn",
                table: "OutboxMessages",
                type: "TEXT",
                nullable: true);

            // Backfill the per-project sequence from existing tasks so the
            // first task created after this migration continues the numbering.
            migrationBuilder.Sql(
                "UPDATE Projects SET NextTaskNumber = (SELECT COUNT(*) FROM Tasks WHERE Tasks.ProjectId = Projects.Id) + 1;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NextTaskNumber",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "Owner",
                table: "OutboxMessages");

            migrationBuilder.DropColumn(
                name: "ProcessingOn",
                table: "OutboxMessages");
        }
    }
}
