using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebApplication1.Migrations
{
    /// <inheritdoc />
    public partial class AddOfflineSyncSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MemoryImages_Memories_MemoryId",
                table: "MemoryImages");

            migrationBuilder.DropIndex(
                name: "IX_MemoryImages_MemoryId",
                table: "MemoryImages");

            migrationBuilder.RenameColumn(
                name: "CreatedAt",
                table: "Memories",
                newName: "UserCreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_Memories_CreatedAt",
                table: "Memories",
                newName: "IX_Memories_UserCreatedAt");

            migrationBuilder.AddColumn<Guid>(
                name: "ClientGeneratedId",
                table: "Memories",
                type: "TEXT",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<DateTime>(
                name: "ServerCreatedAt",
                table: "Memories",
                type: "TEXT",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "Title",
                table: "Memories",
                type: "TEXT",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "Media",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    MemoryId = table.Column<Guid>(type: "TEXT", nullable: false),
                    ImageData = table.Column<byte[]>(type: "BLOB", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Media", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Media_Memories_MemoryId",
                        column: x => x.MemoryId,
                        principalTable: "Memories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Memories_ClientGeneratedId",
                table: "Memories",
                column: "ClientGeneratedId");

            migrationBuilder.CreateIndex(
                name: "IX_Media_MemoryId",
                table: "Media",
                column: "MemoryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Media");

            migrationBuilder.DropIndex(
                name: "IX_Memories_ClientGeneratedId",
                table: "Memories");

            migrationBuilder.DropColumn(
                name: "ClientGeneratedId",
                table: "Memories");

            migrationBuilder.DropColumn(
                name: "ServerCreatedAt",
                table: "Memories");

            migrationBuilder.DropColumn(
                name: "Title",
                table: "Memories");

            migrationBuilder.RenameColumn(
                name: "UserCreatedAt",
                table: "Memories",
                newName: "CreatedAt");

            migrationBuilder.RenameIndex(
                name: "IX_Memories_UserCreatedAt",
                table: "Memories",
                newName: "IX_Memories_CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_MemoryImages_MemoryId",
                table: "MemoryImages",
                column: "MemoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_MemoryImages_Memories_MemoryId",
                table: "MemoryImages",
                column: "MemoryId",
                principalTable: "Memories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
