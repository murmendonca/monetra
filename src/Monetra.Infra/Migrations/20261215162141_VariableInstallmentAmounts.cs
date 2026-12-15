using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Monetra.Infra.Migrations
{
    /// <inheritdoc />
    public partial class VariableInstallmentAmounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal[]>(
                name: "installment_amounts",
                schema: "monetra",
                table: "installment_plan",
                type: "numeric(14,2)[]",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "installment_amounts",
                schema: "monetra",
                table: "installment_plan");
        }
    }
}
