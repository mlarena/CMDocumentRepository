using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMDocumentRepository.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFolderPermissionsAndInheritance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "InheritPermissions",
                table: "Documents",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            // Документы, у которых уже были индивидуальные права, сохраняют их
            // (не начинают наследовать права папки); остальные наследуют права папки
            migrationBuilder.Sql(
                "UPDATE \"Documents\" SET \"InheritPermissions\" = false " +
                "WHERE \"Id\" IN (SELECT DISTINCT \"DocumentId\" FROM \"DocumentPermissions\");");

            migrationBuilder.CreateTable(
                name: "FolderPermissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FolderId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CanRead = table.Column<bool>(type: "boolean", nullable: false),
                    CanEdit = table.Column<bool>(type: "boolean", nullable: false),
                    CanApprove = table.Column<bool>(type: "boolean", nullable: false),
                    CanDelete = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FolderPermissions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FolderPermissions_Folders_FolderId",
                        column: x => x.FolderId,
                        principalTable: "Folders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FolderPermissions_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FolderPermissions_FolderId_UserId",
                table: "FolderPermissions",
                columns: new[] { "FolderId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FolderPermissions_UserId",
                table: "FolderPermissions",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FolderPermissions");

            migrationBuilder.DropColumn(
                name: "InheritPermissions",
                table: "Documents");
        }
    }
}
