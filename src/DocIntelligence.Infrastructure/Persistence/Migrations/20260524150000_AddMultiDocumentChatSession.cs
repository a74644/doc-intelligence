using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocIntelligence.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddMultiDocumentChatSession : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Drop the old FK and index that tied ChatSessions to a single Document
            migrationBuilder.DropForeignKey(
                name: "FK_ChatSessions_Documents_DocumentId",
                table: "ChatSessions");

            migrationBuilder.DropIndex(
                name: "IX_ChatSessions_DocumentId",
                table: "ChatSessions");

            // 2. Drop the single-document column
            migrationBuilder.DropColumn(
                name: "DocumentId",
                table: "ChatSessions");

            // 3. Create the join table that supports many-to-many
            migrationBuilder.CreateTable(
                name: "ChatSessionDocuments",
                columns: table => new
                {
                    ChatSessionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentId    = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChatSessionDocuments",
                        x => new { x.ChatSessionId, x.DocumentId });

                    table.ForeignKey(
                        name: "FK_ChatSessionDocuments_ChatSessions_ChatSessionId",
                        column: x => x.ChatSessionId,
                        principalTable: "ChatSessions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);

                    table.ForeignKey(
                        name: "FK_ChatSessionDocuments_Documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "Documents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChatSessionDocuments_DocumentId",
                table: "ChatSessionDocuments",
                column: "DocumentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ChatSessionDocuments");

            migrationBuilder.AddColumn<Guid>(
                name: "DocumentId",
                table: "ChatSessions",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: Guid.Empty);

            migrationBuilder.CreateIndex(
                name: "IX_ChatSessions_DocumentId",
                table: "ChatSessions",
                column: "DocumentId");

            migrationBuilder.AddForeignKey(
                name: "FK_ChatSessions_Documents_DocumentId",
                table: "ChatSessions",
                column: "DocumentId",
                principalTable: "Documents",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
