using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Monetra.Infra.Migrations
{
    /// <inheritdoc />
    public partial class MonthsAndEntries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "entry_group",
                schema: "monetra",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    workspace_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    sort_order = table.Column<int>(type: "integer", nullable: false),
                    active = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    name_normalized = table.Column<string>(type: "text", nullable: true, computedColumnSql: "lower(name)", stored: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_entry_group", x => x.id);
                    table.CheckConstraint("ck_entry_group_kind", "kind in (1, 2)");
                    table.ForeignKey(
                        name: "fk_entry_group_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalSchema: "monetra",
                        principalTable: "workspace",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "month",
                schema: "monetra",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    workspace_id = table.Column<int>(type: "integer", nullable: false),
                    reference = table.Column<DateOnly>(type: "date", nullable: false),
                    notes = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    closed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_month", x => x.id);
                    table.CheckConstraint("ck_month_reference_first_day", "extract(day from reference) = 1");
                    table.ForeignKey(
                        name: "fk_month_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalSchema: "monetra",
                        principalTable: "workspace",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "entry",
                schema: "monetra",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    workspace_id = table.Column<int>(type: "integer", nullable: false),
                    month_id = table.Column<int>(type: "integer", nullable: false),
                    group_id = table.Column<int>(type: "integer", nullable: false),
                    description = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    amount = table.Column<decimal>(type: "numeric(14,2)", precision: 14, scale: 2, nullable: false),
                    due_day = table.Column<int>(type: "integer", nullable: true),
                    paid_on = table.Column<DateOnly>(type: "date", nullable: true),
                    notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_entry", x => x.id);
                    table.CheckConstraint("ck_entry_amount", "amount >= 0");
                    table.CheckConstraint("ck_entry_due_day", "due_day is null or due_day between 1 and 31");
                    table.ForeignKey(
                        name: "fk_entry_groups_group_id",
                        column: x => x.group_id,
                        principalSchema: "monetra",
                        principalTable: "entry_group",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_entry_months_month_id",
                        column: x => x.month_id,
                        principalSchema: "monetra",
                        principalTable: "month",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_entry_profiles_created_by",
                        column: x => x.created_by,
                        principalSchema: "monetra",
                        principalTable: "profile",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_entry_profiles_updated_by",
                        column: x => x.updated_by,
                        principalSchema: "monetra",
                        principalTable: "profile",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_entry_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalSchema: "monetra",
                        principalTable: "workspace",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_entry_created_by",
                schema: "monetra",
                table: "entry",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_entry_group_id",
                schema: "monetra",
                table: "entry",
                column: "group_id");

            migrationBuilder.CreateIndex(
                name: "ix_entry_month_id",
                schema: "monetra",
                table: "entry",
                column: "month_id");

            migrationBuilder.CreateIndex(
                name: "ix_entry_updated_by",
                schema: "monetra",
                table: "entry",
                column: "updated_by");

            migrationBuilder.CreateIndex(
                name: "ix_entry_workspace_id_group_id",
                schema: "monetra",
                table: "entry",
                columns: new[] { "workspace_id", "group_id" });

            migrationBuilder.CreateIndex(
                name: "ix_entry_group_workspace_id_name_normalized",
                schema: "monetra",
                table: "entry_group",
                columns: new[] { "workspace_id", "name_normalized" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_month_workspace_id_reference",
                schema: "monetra",
                table: "month",
                columns: new[] { "workspace_id", "reference" },
                unique: true);

            // Espaços criados antes desta migration recebem os grupos padrão (mesma lista de Group.Defaults).
            migrationBuilder.Sql("""
                INSERT INTO monetra.entry_group (workspace_id, name, kind, sort_order, active, created_at, updated_at)
                SELECT w.id, d.name, d.kind, d.sort_order, true, now(), now()
                FROM monetra.workspace w
                CROSS JOIN (VALUES
                    ('Entradas', 1, 10),
                    ('Fixos Família', 2, 20),
                    ('Impostos', 2, 30),
                    ('Cartões', 2, 40),
                    ('Demais Despesas', 2, 50),
                    ('Dinheiro', 2, 60)
                ) AS d(name, kind, sort_order)
                WHERE NOT EXISTS (SELECT 1 FROM monetra.entry_group g WHERE g.workspace_id = w.id);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "entry",
                schema: "monetra");

            migrationBuilder.DropTable(
                name: "entry_group",
                schema: "monetra");

            migrationBuilder.DropTable(
                name: "month",
                schema: "monetra");
        }
    }
}
