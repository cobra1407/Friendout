using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Friendout.Domain.Migrations
{
    /// <inheritdoc />
    public partial class AddProposals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "proposals",
                columns: table => new
                {
                    id = table.Column<string>(type: "varchar(191)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    title = table.Column<string>(type: "varchar(191)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    description = table.Column<string>(type: "text", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    window_start = table.Column<DateOnly>(type: "date", nullable: false),
                    window_end = table.Column<DateOnly>(type: "date", nullable: false),
                    response_deadline = table.Column<DateTime>(type: "datetime(3)", nullable: false),
                    status = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    created_by = table.Column<string>(type: "varchar(191)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    converted_activity_id = table.Column<string>(type: "varchar(191)", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    link_url = table.Column<string>(type: "varchar(500)", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    localisation_id = table.Column<string>(type: "varchar(191)", nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    created_at = table.Column<DateTime>(type: "datetime(3)", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proposals", x => x.id);
                    table.ForeignKey(
                        name: "FK_proposals_activities_converted_activity_id",
                        column: x => x.converted_activity_id,
                        principalTable: "activities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_proposals_localisations_localisation_id",
                        column: x => x.localisation_id,
                        principalTable: "localisations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_proposals_users_created_by",
                        column: x => x.created_by,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "proposal_excluded_days",
                columns: table => new
                {
                    id = table.Column<string>(type: "varchar(191)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    proposal_id = table.Column<string>(type: "varchar(191)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    date = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proposal_excluded_days", x => x.id);
                    table.ForeignKey(
                        name: "FK_proposal_excluded_days_proposals_proposal_id",
                        column: x => x.proposal_id,
                        principalTable: "proposals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "proposal_images",
                columns: table => new
                {
                    id = table.Column<string>(type: "varchar(191)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    proposal_id = table.Column<string>(type: "varchar(191)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    image_id = table.Column<string>(type: "varchar(191)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    sort_order = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proposal_images", x => x.id);
                    table.ForeignKey(
                        name: "FK_proposal_images_images_image_id",
                        column: x => x.image_id,
                        principalTable: "images",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_proposal_images_proposals_proposal_id",
                        column: x => x.proposal_id,
                        principalTable: "proposals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "proposal_interests",
                columns: table => new
                {
                    id = table.Column<string>(type: "varchar(191)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    proposal_id = table.Column<string>(type: "varchar(191)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    user_id = table.Column<string>(type: "varchar(191)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    is_interested = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    availability_submitted_at = table.Column<DateTime>(type: "datetime(3)", nullable: true),
                    created_at = table.Column<DateTime>(type: "datetime(3)", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proposal_interests", x => x.id);
                    table.ForeignKey(
                        name: "FK_proposal_interests_proposals_proposal_id",
                        column: x => x.proposal_id,
                        principalTable: "proposals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_proposal_interests_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "proposal_availabilities",
                columns: table => new
                {
                    id = table.Column<string>(type: "varchar(191)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    interest_id = table.Column<string>(type: "varchar(191)", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    date = table.Column<DateOnly>(type: "date", nullable: false),
                    day_parts = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proposal_availabilities", x => x.id);
                    table.ForeignKey(
                        name: "FK_proposal_availabilities_proposal_interests_interest_id",
                        column: x => x.interest_id,
                        principalTable: "proposal_interests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_proposal_availabilities_interest_id_date",
                table: "proposal_availabilities",
                columns: new[] { "interest_id", "date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_proposal_excluded_days_proposal_id_date",
                table: "proposal_excluded_days",
                columns: new[] { "proposal_id", "date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_proposal_images_image_id",
                table: "proposal_images",
                column: "image_id");

            migrationBuilder.CreateIndex(
                name: "IX_proposal_images_proposal_id_image_id",
                table: "proposal_images",
                columns: new[] { "proposal_id", "image_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_proposal_images_proposal_id_sort_order",
                table: "proposal_images",
                columns: new[] { "proposal_id", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "IX_proposal_interests_proposal_id_user_id",
                table: "proposal_interests",
                columns: new[] { "proposal_id", "user_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_proposal_interests_user_id",
                table: "proposal_interests",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_proposals_converted_activity_id",
                table: "proposals",
                column: "converted_activity_id");

            migrationBuilder.CreateIndex(
                name: "IX_proposals_created_by",
                table: "proposals",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "IX_proposals_localisation_id",
                table: "proposals",
                column: "localisation_id");

            migrationBuilder.CreateIndex(
                name: "IX_proposals_status",
                table: "proposals",
                column: "status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "proposal_availabilities");

            migrationBuilder.DropTable(
                name: "proposal_excluded_days");

            migrationBuilder.DropTable(
                name: "proposal_images");

            migrationBuilder.DropTable(
                name: "proposal_interests");

            migrationBuilder.DropTable(
                name: "proposals");
        }
    }
}
