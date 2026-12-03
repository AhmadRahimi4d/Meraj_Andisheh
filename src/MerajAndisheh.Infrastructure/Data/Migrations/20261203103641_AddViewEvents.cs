using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MerajAndisheh.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddViewEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ViewEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ContentId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: true),
                    VisitorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AgeGroupId = table.Column<int>(type: "int", nullable: true),
                    PrimaryTopicId = table.Column<int>(type: "int", nullable: true),
                    OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IsCounted = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ViewEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ViewEvents_AgeGroups_AgeGroupId",
                        column: x => x.AgeGroupId,
                        principalTable: "AgeGroups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ViewEvents_AppUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AppUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ViewEvents_ContentItems_ContentId",
                        column: x => x.ContentId,
                        principalTable: "ContentItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ViewEvents_Topics_PrimaryTopicId",
                        column: x => x.PrimaryTopicId,
                        principalTable: "Topics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ViewEvents_AgeGroupId",
                table: "ViewEvents",
                column: "AgeGroupId");

            migrationBuilder.CreateIndex(
                name: "IX_ViewEvents_ContentId_UserId_OccurredAt",
                table: "ViewEvents",
                columns: new[] { "ContentId", "UserId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ViewEvents_ContentId_VisitorId_OccurredAt",
                table: "ViewEvents",
                columns: new[] { "ContentId", "VisitorId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ViewEvents_OccurredAt",
                table: "ViewEvents",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_ViewEvents_PrimaryTopicId",
                table: "ViewEvents",
                column: "PrimaryTopicId");

            migrationBuilder.CreateIndex(
                name: "IX_ViewEvents_UserId",
                table: "ViewEvents",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ViewEvents");
        }
    }
}
