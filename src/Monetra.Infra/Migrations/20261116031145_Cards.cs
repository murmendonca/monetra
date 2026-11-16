using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Monetra.Infra.Migrations
{
    /// <inheritdoc />
    public partial class Cards : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "card_id",
                schema: "monetra",
                table: "installment_plan",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "card_id",
                schema: "monetra",
                table: "entry",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "declared_amount",
                schema: "monetra",
                table: "entry",
                type: "numeric(14,2)",
                precision: 14,
                scale: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "card",
                schema: "monetra",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    workspace_id = table.Column<int>(type: "integer", nullable: false),
                    group_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    holder = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    due_day = table.Column<int>(type: "integer", nullable: false),
                    is_third_party = table.Column<bool>(type: "boolean", nullable: false),
                    active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    name_normalized = table.Column<string>(type: "text", nullable: true, computedColumnSql: "lower(name)", stored: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_card", x => x.id);
                    table.CheckConstraint("ck_card_due_day", "due_day between 1 and 31");
                    table.ForeignKey(
                        name: "fk_card_groups_group_id",
                        column: x => x.group_id,
                        principalSchema: "monetra",
                        principalTable: "entry_group",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_card_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalSchema: "monetra",
                        principalTable: "workspace",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "card_purchase",
                schema: "monetra",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    workspace_id = table.Column<int>(type: "integer", nullable: false),
                    entry_id = table.Column<int>(type: "integer", nullable: false),
                    description = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    purchase_date = table.Column<DateOnly>(type: "date", nullable: true),
                    installment_plan_id = table.Column<int>(type: "integer", nullable: true),
                    installment_number = table.Column<int>(type: "integer", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_card_purchase", x => x.id);
                    table.CheckConstraint("ck_card_purchase_amount", "amount > 0");
                    table.ForeignKey(
                        name: "fk_card_purchase_entries_entry_id",
                        column: x => x.entry_id,
                        principalSchema: "monetra",
                        principalTable: "entry",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_card_purchase_installment_plans_installment_plan_id",
                        column: x => x.installment_plan_id,
                        principalSchema: "monetra",
                        principalTable: "installment_plan",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_card_purchase_profiles_created_by",
                        column: x => x.created_by,
                        principalSchema: "monetra",
                        principalTable: "profile",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_card_purchase_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalSchema: "monetra",
                        principalTable: "workspace",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_installment_plan_card_id",
                schema: "monetra",
                table: "installment_plan",
                column: "card_id");

            migrationBuilder.CreateIndex(
                name: "ix_entry_card_id",
                schema: "monetra",
                table: "entry",
                column: "card_id");

            migrationBuilder.CreateIndex(
                name: "ix_entry_month_id_card_id",
                schema: "monetra",
                table: "entry",
                columns: new[] { "month_id", "card_id" },
                unique: true,
                filter: "card_id is not null");

            migrationBuilder.CreateIndex(
                name: "ix_card_group_id",
                schema: "monetra",
                table: "card",
                column: "group_id");

            migrationBuilder.CreateIndex(
                name: "ix_card_workspace_id_name_normalized",
                schema: "monetra",
                table: "card",
                columns: new[] { "workspace_id", "name_normalized" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_card_purchase_created_by",
                schema: "monetra",
                table: "card_purchase",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_card_purchase_entry_id",
                schema: "monetra",
                table: "card_purchase",
                column: "entry_id");

            migrationBuilder.CreateIndex(
                name: "ix_card_purchase_installment_plan_id_installment_number",
                schema: "monetra",
                table: "card_purchase",
                columns: new[] { "installment_plan_id", "installment_number" },
                unique: true,
                filter: "installment_plan_id is not null");

            migrationBuilder.CreateIndex(
                name: "ix_card_purchase_workspace_id",
                schema: "monetra",
                table: "card_purchase",
                column: "workspace_id");

            migrationBuilder.AddForeignKey(
                name: "fk_entry_card_card_id",
                schema: "monetra",
                table: "entry",
                column: "card_id",
                principalSchema: "monetra",
                principalTable: "card",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_installment_plan_card_card_id",
                schema: "monetra",
                table: "installment_plan",
                column: "card_id",
                principalSchema: "monetra",
                principalTable: "card",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_entry_card_card_id",
                schema: "monetra",
                table: "entry");

            migrationBuilder.DropForeignKey(
                name: "fk_installment_plan_card_card_id",
                schema: "monetra",
                table: "installment_plan");

            migrationBuilder.DropTable(
                name: "card",
                schema: "monetra");

            migrationBuilder.DropTable(
                name: "card_purchase",
                schema: "monetra");

            migrationBuilder.DropIndex(
                name: "ix_installment_plan_card_id",
                schema: "monetra",
                table: "installment_plan");

            migrationBuilder.DropIndex(
                name: "ix_entry_card_id",
                schema: "monetra",
                table: "entry");

            migrationBuilder.DropIndex(
                name: "ix_entry_month_id_card_id",
                schema: "monetra",
                table: "entry");

            migrationBuilder.DropColumn(
                name: "card_id",
                schema: "monetra",
                table: "installment_plan");

            migrationBuilder.DropColumn(
                name: "card_id",
                schema: "monetra",
                table: "entry");

            migrationBuilder.DropColumn(
                name: "declared_amount",
                schema: "monetra",
                table: "entry");
        }
    }
}
