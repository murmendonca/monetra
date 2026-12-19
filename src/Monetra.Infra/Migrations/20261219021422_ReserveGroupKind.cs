using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Monetra.Infra.Migrations
{
    /// <inheritdoc />
    public partial class ReserveGroupKind : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_entry_group_kind",
                schema: "monetra",
                table: "entry_group");

            migrationBuilder.AddCheckConstraint(
                name: "ck_entry_group_kind",
                schema: "monetra",
                table: "entry_group",
                sql: "kind in (1, 2, 3)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_entry_group_kind",
                schema: "monetra",
                table: "entry_group");

            migrationBuilder.AddCheckConstraint(
                name: "ck_entry_group_kind",
                schema: "monetra",
                table: "entry_group",
                sql: "kind in (1, 2)");
        }
    }
}
