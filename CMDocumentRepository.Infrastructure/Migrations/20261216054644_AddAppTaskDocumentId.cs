using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CMDocumentRepository.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAppTaskDocumentId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DocumentId",
                table: "Tasks",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DocumentId",
                table: "Tasks");
        }
    }
}
