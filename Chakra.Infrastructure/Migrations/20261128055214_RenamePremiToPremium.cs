using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chakra.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RenamePremiToPremium : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Installments_Premis_PremiId",
                table: "Installments");

            migrationBuilder.DropForeignKey(
                name: "FK_PaymentTransactions_Premis_PremiId",
                table: "PaymentTransactions");

            migrationBuilder.DropTable(
                name: "Premis");

            migrationBuilder.DropIndex(
                name: "IX_Installments_MidtransOrderId",
                table: "Installments");

            migrationBuilder.RenameColumn(
                name: "PremiId",
                table: "PaymentTransactions",
                newName: "PremiumId");

            migrationBuilder.RenameIndex(
                name: "IX_PaymentTransactions_PremiId_Status",
                table: "PaymentTransactions",
                newName: "IX_PaymentTransactions_PremiumId_Status");

            migrationBuilder.RenameColumn(
                name: "PremisProcessed",
                table: "JobRuns",
                newName: "PremiumsProcessed");

            migrationBuilder.RenameColumn(
                name: "PremiId",
                table: "Installments",
                newName: "PremiumId");

            migrationBuilder.RenameColumn(
                name: "MidtransOrderId",
                table: "Installments",
                newName: "PaymentOrderId");

            migrationBuilder.RenameIndex(
                name: "IX_Installments_PremiId_InstallmentNumber",
                table: "Installments",
                newName: "IX_Installments_PremiumId_InstallmentNumber");

            migrationBuilder.RenameIndex(
                name: "IX_Installments_PremiId",
                table: "Installments",
                newName: "IX_Installments_PremiumId");

            migrationBuilder.CreateTable(
                name: "Premiums",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "numeric", nullable: false),
                    BaseInstallmentAmount = table.Column<decimal>(type: "numeric", nullable: false),
                    TenorMonths = table.Column<int>(type: "integer", nullable: false),
                    DueDayOfMonth = table.Column<int>(type: "integer", nullable: false),
                    GracePeriodDays = table.Column<int>(type: "integer", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    RemindersPaused = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    RemindersPausedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RemindersPausedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Premiums", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Premiums_Users_RemindersPausedByUserId",
                        column: x => x.RemindersPausedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Premiums_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Installments_PaymentOrderId",
                table: "Installments",
                column: "PaymentOrderId",
                unique: true,
                filter: "\"PaymentOrderId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Premiums_RemindersPausedByUserId",
                table: "Premiums",
                column: "RemindersPausedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Premiums_UserId",
                table: "Premiums",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Installments_Premiums_PremiumId",
                table: "Installments",
                column: "PremiumId",
                principalTable: "Premiums",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PaymentTransactions_Premiums_PremiumId",
                table: "PaymentTransactions",
                column: "PremiumId",
                principalTable: "Premiums",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Installments_Premiums_PremiumId",
                table: "Installments");

            migrationBuilder.DropForeignKey(
                name: "FK_PaymentTransactions_Premiums_PremiumId",
                table: "PaymentTransactions");

            migrationBuilder.DropTable(
                name: "Premiums");

            migrationBuilder.DropIndex(
                name: "IX_Installments_PaymentOrderId",
                table: "Installments");

            migrationBuilder.RenameColumn(
                name: "PremiumId",
                table: "PaymentTransactions",
                newName: "PremiId");

            migrationBuilder.RenameIndex(
                name: "IX_PaymentTransactions_PremiumId_Status",
                table: "PaymentTransactions",
                newName: "IX_PaymentTransactions_PremiId_Status");

            migrationBuilder.RenameColumn(
                name: "PremiumsProcessed",
                table: "JobRuns",
                newName: "PremisProcessed");

            migrationBuilder.RenameColumn(
                name: "PremiumId",
                table: "Installments",
                newName: "PremiId");

            migrationBuilder.RenameColumn(
                name: "PaymentOrderId",
                table: "Installments",
                newName: "MidtransOrderId");

            migrationBuilder.RenameIndex(
                name: "IX_Installments_PremiumId_InstallmentNumber",
                table: "Installments",
                newName: "IX_Installments_PremiId_InstallmentNumber");

            migrationBuilder.RenameIndex(
                name: "IX_Installments_PremiumId",
                table: "Installments",
                newName: "IX_Installments_PremiId");

            migrationBuilder.CreateTable(
                name: "Premis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DueDay = table.Column<int>(type: "integer", nullable: false),
                    GracePeriodDays = table.Column<int>(type: "integer", nullable: false),
                    InstallmentAmount = table.Column<decimal>(type: "numeric", nullable: false),
                    RemindersPaused = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    RemindersPausedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RemindersPausedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Tenor = table.Column<int>(type: "integer", nullable: false),
                    TotalAmount = table.Column<decimal>(type: "numeric", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Premis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Premis_Users_RemindersPausedByUserId",
                        column: x => x.RemindersPausedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Premis_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Installments_MidtransOrderId",
                table: "Installments",
                column: "MidtransOrderId",
                unique: true,
                filter: "\"MidtransOrderId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Premis_RemindersPausedByUserId",
                table: "Premis",
                column: "RemindersPausedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Premis_UserId",
                table: "Premis",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Installments_Premis_PremiId",
                table: "Installments",
                column: "PremiId",
                principalTable: "Premis",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PaymentTransactions_Premis_PremiId",
                table: "PaymentTransactions",
                column: "PremiId",
                principalTable: "Premis",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
