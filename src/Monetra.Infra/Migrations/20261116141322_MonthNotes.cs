using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Monetra.Infra.Migrations
{
    /// <inheritdoc />
    public partial class MonthNotes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "month_note",
                schema: "monetra",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    month_id = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    content = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_month_note", x => x.id);
                    table.ForeignKey(
                        name: "fk_month_note_month_month_id",
                        column: x => x.month_id,
                        principalSchema: "monetra",
                        principalTable: "month",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_month_note_profiles_created_by",
                        column: x => x.created_by,
                        principalSchema: "monetra",
                        principalTable: "profile",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_month_note_profiles_updated_by",
                        column: x => x.updated_by,
                        principalSchema: "monetra",
                        principalTable: "profile",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_month_note_created_by",
                schema: "monetra",
                table: "month_note",
                column: "created_by");

            migrationBuilder.CreateIndex(
                name: "ix_month_note_month_id",
                schema: "monetra",
                table: "month_note",
                column: "month_id");

            migrationBuilder.CreateIndex(
                name: "ix_month_note_updated_by",
                schema: "monetra",
                table: "month_note",
                column: "updated_by");

            // O texto único de cada mês vira a primeira anotação, em nome do dono do espaço.
            migrationBuilder.Sql("""
                insert into monetra.month_note (month_id, title, content, created_by, updated_by, created_at, updated_at)
                select m.id,
                       case when m.notes like 'Importado da planilha%' then 'Anotações da planilha' end,
                       m.notes, w.owner_id, w.owner_id, m.updated_at, m.updated_at
                  from monetra.month m
                  join monetra.workspace w on w.id = m.workspace_id
                 where coalesce(trim(m.notes), '') <> '';
                """);

            migrationBuilder.DropColumn(
                name: "notes",
                schema: "monetra",
                table: "month");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "notes",
                schema: "monetra",
                table: "month",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);

            // Junta as anotações de volta num texto só (cortado no limite antigo).
            migrationBuilder.Sql("""
                update monetra.month m
                   set notes = left(n.text, 4000)
                  from (select month_id,
                               string_agg(coalesce(title || E'\n', '') || content, E'\n\n' order by created_at, id) as text
                          from monetra.month_note
                         group by month_id) n
                 where n.month_id = m.id;
                """);

            migrationBuilder.DropTable(
                name: "month_note",
                schema: "monetra");
        }
    }
}
