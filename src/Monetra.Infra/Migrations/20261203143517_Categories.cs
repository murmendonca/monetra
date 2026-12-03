using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Monetra.Infra.Migrations
{
    /// <inheritdoc />
    public partial class Categories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "category_id",
                schema: "monetra",
                table: "recurrence",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "category_id",
                schema: "monetra",
                table: "installment_plan",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "category_id",
                schema: "monetra",
                table: "entry",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "category_id",
                schema: "monetra",
                table: "card_purchase",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "category",
                schema: "monetra",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    workspace_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    name_normalized = table.Column<string>(type: "text", nullable: true, computedColumnSql: "lower(name)", stored: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_category", x => x.id);
                    table.ForeignKey(
                        name: "fk_category_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalSchema: "monetra",
                        principalTable: "workspace",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_recurrence_category_id",
                schema: "monetra",
                table: "recurrence",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_installment_plan_category_id",
                schema: "monetra",
                table: "installment_plan",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_entry_category_id",
                schema: "monetra",
                table: "entry",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_card_purchase_category_id",
                schema: "monetra",
                table: "card_purchase",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_category_workspace_id_name_normalized",
                schema: "monetra",
                table: "category",
                columns: new[] { "workspace_id", "name_normalized" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_card_purchase_categories_category_id",
                schema: "monetra",
                table: "card_purchase",
                column: "category_id",
                principalSchema: "monetra",
                principalTable: "category",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_entry_category_category_id",
                schema: "monetra",
                table: "entry",
                column: "category_id",
                principalSchema: "monetra",
                principalTable: "category",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_installment_plan_category_category_id",
                schema: "monetra",
                table: "installment_plan",
                column: "category_id",
                principalSchema: "monetra",
                principalTable: "category",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_recurrence_category_category_id",
                schema: "monetra",
                table: "recurrence",
                column: "category_id",
                principalSchema: "monetra",
                principalTable: "category",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_card_purchase_categories_category_id",
                schema: "monetra",
                table: "card_purchase");

            migrationBuilder.DropForeignKey(
                name: "fk_entry_category_category_id",
                schema: "monetra",
                table: "entry");

            migrationBuilder.DropForeignKey(
                name: "fk_installment_plan_category_category_id",
                schema: "monetra",
                table: "installment_plan");

            migrationBuilder.DropForeignKey(
                name: "fk_recurrence_category_category_id",
                schema: "monetra",
                table: "recurrence");

            migrationBuilder.DropTable(
                name: "category",
                schema: "monetra");

            migrationBuilder.DropIndex(
                name: "ix_recurrence_category_id",
                schema: "monetra",
                table: "recurrence");

            migrationBuilder.DropIndex(
                name: "ix_installment_plan_category_id",
                schema: "monetra",
                table: "installment_plan");

            migrationBuilder.DropIndex(
                name: "ix_entry_category_id",
                schema: "monetra",
                table: "entry");

            migrationBuilder.DropIndex(
                name: "ix_card_purchase_category_id",
                schema: "monetra",
                table: "card_purchase");

            migrationBuilder.DropColumn(
                name: "category_id",
                schema: "monetra",
                table: "recurrence");

            migrationBuilder.DropColumn(
                name: "category_id",
                schema: "monetra",
                table: "installment_plan");

            migrationBuilder.DropColumn(
                name: "category_id",
                schema: "monetra",
                table: "entry");

            migrationBuilder.DropColumn(
                name: "category_id",
                schema: "monetra",
                table: "card_purchase");
        }
    }
}
