using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Monetra.Infra.Migrations
{
    /// <inheritdoc />
    public partial class AuditAuthors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "updated_by",
                schema: "monetra",
                table: "recurrence",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "updated_by",
                schema: "monetra",
                table: "installment_plan",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "created_by",
                schema: "monetra",
                table: "entry_group",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "updated_by",
                schema: "monetra",
                table: "entry_group",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "paid_by",
                schema: "monetra",
                table: "entry",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "created_by",
                schema: "monetra",
                table: "category",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "updated_by",
                schema: "monetra",
                table: "category",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "updated_by",
                schema: "monetra",
                table: "card_purchase",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "created_by",
                schema: "monetra",
                table: "card",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "updated_by",
                schema: "monetra",
                table: "card",
                type: "uuid",
                nullable: true);

            // Registros antigos: a última alteração passa a ser de quem criou; pagos ficam com quem fez a última alteração.
            migrationBuilder.Sql("update monetra.recurrence set updated_by = created_by;");
            migrationBuilder.Sql("update monetra.installment_plan set updated_by = created_by;");
            migrationBuilder.Sql("update monetra.card_purchase set updated_by = created_by;");
            migrationBuilder.Sql("update monetra.entry set paid_by = updated_by where paid_on is not null;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "updated_by",
                schema: "monetra",
                table: "recurrence");

            migrationBuilder.DropColumn(
                name: "updated_by",
                schema: "monetra",
                table: "installment_plan");

            migrationBuilder.DropColumn(
                name: "created_by",
                schema: "monetra",
                table: "entry_group");

            migrationBuilder.DropColumn(
                name: "updated_by",
                schema: "monetra",
                table: "entry_group");

            migrationBuilder.DropColumn(
                name: "paid_by",
                schema: "monetra",
                table: "entry");

            migrationBuilder.DropColumn(
                name: "created_by",
                schema: "monetra",
                table: "category");

            migrationBuilder.DropColumn(
                name: "updated_by",
                schema: "monetra",
                table: "category");

            migrationBuilder.DropColumn(
                name: "updated_by",
                schema: "monetra",
                table: "card_purchase");

            migrationBuilder.DropColumn(
                name: "created_by",
                schema: "monetra",
                table: "card");

            migrationBuilder.DropColumn(
                name: "updated_by",
                schema: "monetra",
                table: "card");
        }
    }
}
