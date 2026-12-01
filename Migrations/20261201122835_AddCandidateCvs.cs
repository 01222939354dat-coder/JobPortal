using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobPortal.Migrations
{
    /// <inheritdoc />
    public partial class AddCandidateCvs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CandidateCvId",
                table: "Applications",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CandidateCvs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CandidateId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Template = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    JobPosition = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    DateOfBirth = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PortfolioUrl = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    Summary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Skills = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Education = table.Column<string>(type: "nvarchar(3000)", maxLength: 3000, nullable: true),
                    Experience = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Projects = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Certifications = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Languages = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CandidateCvs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CandidateCvs_AspNetUsers_CandidateId",
                        column: x => x.CandidateId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Applications_CandidateCvId",
                table: "Applications",
                column: "CandidateCvId");

            migrationBuilder.CreateIndex(
                name: "IX_CandidateCvs_CandidateId",
                table: "CandidateCvs",
                column: "CandidateId");

            migrationBuilder.AddForeignKey(
                name: "FK_Applications_CandidateCvs_CandidateCvId",
                table: "Applications",
                column: "CandidateCvId",
                principalTable: "CandidateCvs",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Applications_CandidateCvs_CandidateCvId",
                table: "Applications");

            migrationBuilder.DropTable(
                name: "CandidateCvs");

            migrationBuilder.DropIndex(
                name: "IX_Applications_CandidateCvId",
                table: "Applications");

            migrationBuilder.DropColumn(
                name: "CandidateCvId",
                table: "Applications");
        }
    }
}
