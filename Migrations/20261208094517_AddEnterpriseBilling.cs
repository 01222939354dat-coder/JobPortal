using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobPortal.Migrations
{
    /// <inheritdoc />
    public partial class AddEnterpriseBilling : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FeaturedUntil",
                table: "Jobs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsFeatured",
                table: "Jobs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsPriorityReview",
                table: "Jobs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsUrgent",
                table: "Jobs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "FreeAiUsesUsed",
                table: "Companies",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsPublic",
                table: "CandidateCvs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "ServicePlans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Price = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    DurationDays = table.Column<int>(type: "int", nullable: false),
                    MaxActiveJobs = table.Column<int>(type: "int", nullable: true),
                    MaxFeaturedJobs = table.Column<int>(type: "int", nullable: false),
                    FeaturedDays = table.Column<int>(type: "int", nullable: false),
                    MaxCvUnlocks = table.Column<int>(type: "int", nullable: true),
                    MaxAiUses = table.Column<int>(type: "int", nullable: true),
                    PriorityApproval = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServicePlans", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PaymentOrders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OrderCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ServicePlanId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,0)", precision: 18, scale: 0, nullable: false),
                    PaymentMethod = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TransferContent = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TransferNote = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AdminNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ConfirmedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TransferredAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PaidAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentOrders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PaymentOrders_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentOrders_ServicePlans_ServicePlanId",
                        column: x => x.ServicePlanId,
                        principalTable: "ServicePlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CompanySubscriptions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ServicePlanId = table.Column<int>(type: "int", nullable: false),
                    PaymentOrderId = table.Column<int>(type: "int", nullable: true),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaxActiveJobs = table.Column<int>(type: "int", nullable: true),
                    MaxFeaturedJobs = table.Column<int>(type: "int", nullable: false),
                    FeaturedDays = table.Column<int>(type: "int", nullable: false),
                    MaxCvUnlocks = table.Column<int>(type: "int", nullable: true),
                    MaxAiUses = table.Column<int>(type: "int", nullable: true),
                    PriorityApproval = table.Column<bool>(type: "bit", nullable: false),
                    FeaturedUsed = table.Column<int>(type: "int", nullable: false),
                    CvUnlocksUsed = table.Column<int>(type: "int", nullable: false),
                    AiUsesUsed = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanySubscriptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CompanySubscriptions_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CompanySubscriptions_PaymentOrders_PaymentOrderId",
                        column: x => x.PaymentOrderId,
                        principalTable: "PaymentOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_CompanySubscriptions_ServicePlans_ServicePlanId",
                        column: x => x.ServicePlanId,
                        principalTable: "ServicePlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CvUnlocks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    CandidateCvId = table.Column<int>(type: "int", nullable: false),
                    CompanySubscriptionId = table.Column<int>(type: "int", nullable: true),
                    UnlockedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CvUnlocks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CvUnlocks_CandidateCvs_CandidateCvId",
                        column: x => x.CandidateCvId,
                        principalTable: "CandidateCvs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CvUnlocks_Companies_CompanyId",
                        column: x => x.CompanyId,
                        principalTable: "Companies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CvUnlocks_CompanySubscriptions_CompanySubscriptionId",
                        column: x => x.CompanySubscriptionId,
                        principalTable: "CompanySubscriptions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_IsFeatured_FeaturedUntil",
                table: "Jobs",
                columns: new[] { "IsFeatured", "FeaturedUntil" });

            migrationBuilder.CreateIndex(
                name: "IX_CompanySubscriptions_CompanyId_Status_EndDate",
                table: "CompanySubscriptions",
                columns: new[] { "CompanyId", "Status", "EndDate" });

            migrationBuilder.CreateIndex(
                name: "IX_CompanySubscriptions_PaymentOrderId",
                table: "CompanySubscriptions",
                column: "PaymentOrderId");

            migrationBuilder.CreateIndex(
                name: "IX_CompanySubscriptions_ServicePlanId",
                table: "CompanySubscriptions",
                column: "ServicePlanId");

            migrationBuilder.CreateIndex(
                name: "IX_CvUnlocks_CandidateCvId",
                table: "CvUnlocks",
                column: "CandidateCvId");

            migrationBuilder.CreateIndex(
                name: "IX_CvUnlocks_CompanyId_CandidateCvId",
                table: "CvUnlocks",
                columns: new[] { "CompanyId", "CandidateCvId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CvUnlocks_CompanySubscriptionId",
                table: "CvUnlocks",
                column: "CompanySubscriptionId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentOrders_CompanyId_CreatedAt",
                table: "PaymentOrders",
                columns: new[] { "CompanyId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentOrders_OrderCode",
                table: "PaymentOrders",
                column: "OrderCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PaymentOrders_ServicePlanId",
                table: "PaymentOrders",
                column: "ServicePlanId");

            migrationBuilder.CreateIndex(
                name: "IX_ServicePlans_Code",
                table: "ServicePlans",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CvUnlocks");

            migrationBuilder.DropTable(
                name: "CompanySubscriptions");

            migrationBuilder.DropTable(
                name: "PaymentOrders");

            migrationBuilder.DropTable(
                name: "ServicePlans");

            migrationBuilder.DropIndex(
                name: "IX_Jobs_IsFeatured_FeaturedUntil",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "FeaturedUntil",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "IsFeatured",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "IsPriorityReview",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "IsUrgent",
                table: "Jobs");

            migrationBuilder.DropColumn(
                name: "FreeAiUsesUsed",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "IsPublic",
                table: "CandidateCvs");
        }
    }
}
