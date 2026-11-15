using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ContractInvoice.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentContractAllocations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PaymentAllocations_GoodPerformance",
                table: "PaymentAllocations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PaymentAllocations_InsuranceDeposit",
                table: "PaymentAllocations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PaymentAllocations_ObligationsDeposit",
                table: "PaymentAllocations");

            migrationBuilder.DropColumn(
                name: "GoodPerformance",
                table: "PaymentAllocations");

            migrationBuilder.DropColumn(
                name: "InsuranceDeposit",
                table: "PaymentAllocations");

            migrationBuilder.DropColumn(
                name: "ObligationsDeposit",
                table: "PaymentAllocations");

            migrationBuilder.CreateTable(
                name: "PaymentContractAllocations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PaymentDocumentId = table.Column<int>(type: "int", nullable: false),
                    ContractId = table.Column<int>(type: "int", nullable: false),
                    GoodPerformance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    InsuranceDeposit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    ObligationsDeposit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentContractAllocations", x => x.Id);
                    table.CheckConstraint("CK_PaymentContractAllocations_GoodPerformance", "[GoodPerformance] >= 0");
                    table.CheckConstraint("CK_PaymentContractAllocations_InsuranceDeposit", "[InsuranceDeposit] >= 0");
                    table.CheckConstraint("CK_PaymentContractAllocations_ObligationsDeposit", "[ObligationsDeposit] >= 0");
                    table.ForeignKey(
                        name: "FK_PaymentContractAllocations_Contracts_ContractId",
                        column: x => x.ContractId,
                        principalTable: "Contracts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PaymentContractAllocations_PaymentDocuments_PaymentDocumentId",
                        column: x => x.PaymentDocumentId,
                        principalTable: "PaymentDocuments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentContractAllocations_ContractId",
                table: "PaymentContractAllocations",
                column: "ContractId");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentContractAllocations_PaymentDocumentId_ContractId",
                table: "PaymentContractAllocations",
                columns: new[] { "PaymentDocumentId", "ContractId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PaymentContractAllocations");

            migrationBuilder.AddColumn<decimal>(
                name: "GoodPerformance",
                table: "PaymentAllocations",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "InsuranceDeposit",
                table: "PaymentAllocations",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ObligationsDeposit",
                table: "PaymentAllocations",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaymentAllocations_GoodPerformance",
                table: "PaymentAllocations",
                sql: "[GoodPerformance] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaymentAllocations_InsuranceDeposit",
                table: "PaymentAllocations",
                sql: "[InsuranceDeposit] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaymentAllocations_ObligationsDeposit",
                table: "PaymentAllocations",
                sql: "[ObligationsDeposit] >= 0");
        }
    }
}
