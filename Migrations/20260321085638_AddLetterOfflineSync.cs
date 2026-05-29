using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebApplication1.Migrations
{
    /// <inheritdoc />
    public partial class AddLetterOfflineSync : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Letters_CreatedAt",
                table: "Letters");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Letters",
                newName: "UserCreatedAt");

            migrationBuilder.AddColumn<Guid>(
                name: "ClientGeneratedId",
                table: "Letters",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<DateTime>(
                name: "ServerCreatedAt",
                table: "Letters",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.CreateIndex(
                name: "IX_Letters_ClientGeneratedId",
                table: "Letters",
                column: "ClientGeneratedId");

            migrationBuilder.CreateIndex(
                name: "IX_Letters_ServerCreatedAt",
                table: "Letters",
                column: "ServerCreatedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Letters_ClientGeneratedId",
                table: "Letters");

            migrationBuilder.DropIndex(
                name: "IX_Letters_ServerCreatedAt",
                table: "Letters");

            migrationBuilder.DropColumn(
                name: "ClientGeneratedId",
                table: "Letters");

            migrationBuilder.DropColumn(
                name: "ServerCreatedAt",
                table: "Letters");

            migrationBuilder.RenameColumn(
                name: "UserCreatedAt",
                table: "Letters",
                newName: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Letters_CreatedAt",
                table: "Letters",
                column: "CreatedAt");
        }
    }
}
