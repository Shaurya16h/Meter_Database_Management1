using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MDMS.Infrastructure.PostgreSql.Migrations
{
    /// <inheritdoc />
    public partial class Phase3MeterCommands : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BulkCommandRequest",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedById = table.Column<int>(type: "integer", nullable: false),
                    CommandType = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BulkCommandRequest", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BulkCommandRequest_Users_RequestedById",
                        column: x => x.RequestedById,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MeterCommand",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BulkCommandRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    MeterId = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Result = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MeterCommand", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MeterCommand_BulkCommandRequest_BulkCommandRequestId",
                        column: x => x.BulkCommandRequestId,
                        principalTable: "BulkCommandRequest",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MeterCommand_Meters_MeterId",
                        column: x => x.MeterId,
                        principalTable: "Meters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BulkCommandRequest_RequestedById",
                table: "BulkCommandRequest",
                column: "RequestedById");

            migrationBuilder.CreateIndex(
                name: "IX_MeterCommand_BulkCommandRequestId_MeterId",
                table: "MeterCommand",
                columns: new[] { "BulkCommandRequestId", "MeterId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MeterCommand_MeterId",
                table: "MeterCommand",
                column: "MeterId");

            migrationBuilder.CreateIndex(
                name: "IX_MeterCommand_Status",
                table: "MeterCommand",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MeterCommand");

            migrationBuilder.DropTable(
                name: "BulkCommandRequest");
        }
    }
}
