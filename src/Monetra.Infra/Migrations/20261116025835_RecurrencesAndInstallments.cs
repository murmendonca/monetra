using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Monetra.Infra.Migrations
{
    /// <inheritdoc />
    public partial class RecurrencesAndInstallments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "installment_number",
                schema: "monetra",
                table: "entry",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "installment_plan_id",
                schema: "monetra",
                table: "entry",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "recurrence_id",
                schema: "monetra",
                table: "entry",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "installment_plan",
                schema: "monetra",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    workspace_id = table.Column<int>(type: "integer", nullable: false),
                    group_id = table.Column<int>(type: "integer", nullable: false),
                    description = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    installment_amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    total_installments = table.Column<int>(type: "integer", nullable: false),
                    first_installment_number = table.Column<int>(type: "integer", nullable: false),
                    first_month = table.Column<DateOnly>(type: "date", nullable: false),
                    due_day = table.Column<int>(type: "integer", nullable: true),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ended_after_month = table.Column<DateOnly>(type: "date", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_installment_plan", x => x.id);
                    table.CheckConstraint("ck_installment_plan_amount", "installment_amount >= 0");
                    table.CheckConstraint("ck_installment_plan_due_day", "due_day is null or due_day between 1 and 31");
                    table.CheckConstraint("ck_installment_plan_first", "first_installment_number between 1 and total_installments");
                    table.CheckConstraint("ck_installment_plan_total", "total_installments between 1 and 480");
                    table.ForeignKey(
                        name: "fk_installment_plan_entry_group_group_id",
                        column: x => x.group_id,
                        principalSchema: "monetra",
                        principalTable: "entry_group",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_installment_plan_profiles_created_by",
                        column: x => x.created_by,
                        principalSchema: "monetra",
                        principalTable: "profile",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_installment_plan_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalSchema: "monetra",
                        principalTable: "workspace",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "recurrence",
                schema: "monetra",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    workspace_id = table.Column<int>(type: "integer", nullable: false),
                    group_id = table.Column<int>(type: "integer", nullable: false),
                    description = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    due_day = table.Column<int>(type: "integer", nullable: true),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    start_month = table.Column<DateOnly>(type: "date", nullable: false),
                    end_month = table.Column<DateOnly>(type: "date", nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_recurrence", x => x.id);
                    table.CheckConstraint("ck_recurrence_amount", "amount >= 0");
                    table.CheckConstraint("ck_recurrence_due_day", "due_day is null or due_day between 1 and 31");
                    table.ForeignKey(
                        name: "fk_recurrence_entry_group_group_id",
                        column: x => x.group_id,
                        principalSchema: "monetra",
                        principalTable: "entry_group",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_recurrence_profile_created_by",
                        column: x => x.created_by,
                        principalSchema: "monetra",
                        principalTable: "profile",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_recurrence_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalSchema: "monetra",
                        principalTable: "workspace",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_entry_installment_plan_id_installment_number",
                schema: "monetra",
                table: "entry",
                columns: new[] { "installment_plan_id", "installment_number" },
                unique: true,
                filter: "installment_plan_id is not null");

            migrationBuilder.CreateIndex(
                name: "ix_entry_month_id_recurrence_id",
                schema: "monetra",
                table: "entry",
                columns: new[] { "month_id", "recurrence_id" },
                unique: true,
                filter: "recurrence_id is not null");

            migrationBuilder.CreateIndex(
                name: "ix_entry_recurrence_id",
                schema: "monetra",
                table: "entry",
                column: "recurrence_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_entry_installment",
                schema: "monetra",
                table: "entry",
                sql: "installment_plan_id is null or installment_number is not null");

            migrationBuilder.CreateIndex(
                name: "ix_installment_plan_created_by",
                schema: "monetra",
                table: "installment_plan",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_installment_plan_group_id",
                schema: "monetra",
                table: "installment_plan",
                column: "group_id");

            migrationBuilder.CreateIndex(
                name: "ix_installment_plan_workspace_id",
                schema: "monetra",
                table: "installment_plan",
                column: "workspace_id");

            migrationBuilder.CreateIndex(
                name: "ix_recurrence_created_by",
                schema: "monetra",
                table: "recurrence",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_recurrence_group_id",
                schema: "monetra",
                table: "recurrence",
                column: "group_id");

            migrationBuilder.CreateIndex(
                name: "ix_recurrence_workspace_id",
                schema: "monetra",
                table: "recurrence",
                column: "workspace_id");

            migrationBuilder.AddForeignKey(
                name: "fk_entry_installment_plans_installment_plan_id",
                schema: "monetra",
                table: "entry",
                column: "installment_plan_id",
                principalSchema: "monetra",
                principalTable: "installment_plan",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "fk_entry_recurrences_recurrence_id",
                schema: "monetra",
                table: "entry",
                column: "recurrence_id",
                principalSchema: "monetra",
                principalTable: "recurrence",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_entry_installment_plans_installment_plan_id",
                schema: "monetra",
                table: "entry");

            migrationBuilder.DropForeignKey(
                name: "fk_entry_recurrences_recurrence_id",
                schema: "monetra",
                table: "entry");

            migrationBuilder.DropTable(
                name: "installment_plan",
                schema: "monetra");

            migrationBuilder.DropTable(
                name: "recurrence",
                schema: "monetra");

            migrationBuilder.DropIndex(
                name: "ix_entry_installment_plan_id_installment_number",
                schema: "monetra",
                table: "entry");

            migrationBuilder.DropIndex(
                name: "ix_entry_month_id_recurrence_id",
                schema: "monetra",
                table: "entry");

            migrationBuilder.DropIndex(
                name: "ix_entry_recurrence_id",
                schema: "monetra",
                table: "entry");

            migrationBuilder.DropCheckConstraint(
                name: "ck_entry_installment",
                schema: "monetra",
                table: "entry");

            migrationBuilder.DropColumn(
                name: "installment_number",
                schema: "monetra",
                table: "entry");

            migrationBuilder.DropColumn(
                name: "installment_plan_id",
                schema: "monetra",
                table: "entry");

            migrationBuilder.DropColumn(
                name: "recurrence_id",
                schema: "monetra",
                table: "entry");
        }
    }
}
