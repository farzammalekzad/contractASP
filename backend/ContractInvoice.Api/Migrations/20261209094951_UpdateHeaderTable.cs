using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ContractInvoice.Api.Migrations
{
    /// <inheritdoc />
    public partial class UpdateHeaderTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ContractAttachments_Contracts_ContractId",
                table: "ContractAttachments");

            migrationBuilder.DropForeignKey(
                name: "FK_Contracts_Principals_PrincipalId",
                table: "Contracts");

            migrationBuilder.DropForeignKey(
                name: "FK_invoice_Contracts_ContractId",
                table: "invoice");

            migrationBuilder.DropForeignKey(
                name: "FK_PaymentContractAllocations_Contracts_ContractId",
                table: "PaymentContractAllocations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Contracts",
                table: "Contracts");

            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.RenameTable(
                name: "Contracts",
                newName: "Header",
                newSchema: "dbo");

            migrationBuilder.RenameIndex(
                name: "IX_Contracts_PrincipalId",
                schema: "dbo",
                table: "Header",
                newName: "IX_Header_PrincipalId");

            migrationBuilder.RenameIndex(
                name: "IX_Contracts_ContractNo",
                schema: "dbo",
                table: "Header",
                newName: "IX_Header_ContractNo");

            migrationBuilder.AlterColumn<decimal>(
                name: "Price",
                schema: "dbo",
                table: "Header",
                type: "decimal(19,0)",
                precision: 19,
                scale: 0,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "OutSourcePrice",
                schema: "dbo",
                table: "Header",
                type: "decimal(19,0)",
                precision: 19,
                scale: 0,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "AdvancePaymentAmount",
                schema: "dbo",
                table: "Header",
                type: "decimal(19,0)",
                precision: 19,
                scale: 0,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Header",
                schema: "dbo",
                table: "Header",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ContractAttachments_Header_ContractId",
                table: "ContractAttachments",
                column: "ContractId",
                principalSchema: "dbo",
                principalTable: "Header",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Header_Principals_PrincipalId",
                schema: "dbo",
                table: "Header",
                column: "PrincipalId",
                principalTable: "Principals",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_invoice_Header_ContractId",
                table: "invoice",
                column: "ContractId",
                principalSchema: "dbo",
                principalTable: "Header",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PaymentContractAllocations_Header_ContractId",
                table: "PaymentContractAllocations",
                column: "ContractId",
                principalSchema: "dbo",
                principalTable: "Header",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ContractAttachments_Header_ContractId",
                table: "ContractAttachments");

            migrationBuilder.DropForeignKey(
                name: "FK_Header_Principals_PrincipalId",
                schema: "dbo",
                table: "Header");

            migrationBuilder.DropForeignKey(
                name: "FK_invoice_Header_ContractId",
                table: "invoice");

            migrationBuilder.DropForeignKey(
                name: "FK_PaymentContractAllocations_Header_ContractId",
                table: "PaymentContractAllocations");

            migrationBuilder.DropPrimaryKey(
                name: "PK_Header",
                schema: "dbo",
                table: "Header");

            migrationBuilder.RenameTable(
                name: "Header",
                schema: "dbo",
                newName: "Contracts");

            migrationBuilder.RenameIndex(
                name: "IX_Header_PrincipalId",
                table: "Contracts",
                newName: "IX_Contracts_PrincipalId");

            migrationBuilder.RenameIndex(
                name: "IX_Header_ContractNo",
                table: "Contracts",
                newName: "IX_Contracts_ContractNo");

            migrationBuilder.AlterColumn<decimal>(
                name: "Price",
                table: "Contracts",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(19,0)",
                oldPrecision: 19,
                oldScale: 0,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "OutSourcePrice",
                table: "Contracts",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(19,0)",
                oldPrecision: 19,
                oldScale: 0,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "AdvancePaymentAmount",
                table: "Contracts",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "decimal(19,0)",
                oldPrecision: 19,
                oldScale: 0,
                oldNullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_Contracts",
                table: "Contracts",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ContractAttachments_Contracts_ContractId",
                table: "ContractAttachments",
                column: "ContractId",
                principalTable: "Contracts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Contracts_Principals_PrincipalId",
                table: "Contracts",
                column: "PrincipalId",
                principalTable: "Principals",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_invoice_Contracts_ContractId",
                table: "invoice",
                column: "ContractId",
                principalTable: "Contracts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PaymentContractAllocations_Contracts_ContractId",
                table: "PaymentContractAllocations",
                column: "ContractId",
                principalTable: "Contracts",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
