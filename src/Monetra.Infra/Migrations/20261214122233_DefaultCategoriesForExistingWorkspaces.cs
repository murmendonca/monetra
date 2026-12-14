using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Monetra.Infra.Migrations
{
    /// <inheritdoc />
    public partial class DefaultCategoriesForExistingWorkspaces : Migration
    {
        /// <summary>
        /// Espaços criados antes das categorias padrão ganham as que ainda não têm (comparando o nome sem diferenciar
        /// maiúsculas). As que o espaço já tem, ativas ou não, ficam como estão.
        /// </summary>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO monetra.category (workspace_id, name)
                SELECT w.id, d.name
                FROM monetra.workspace w
                CROSS JOIN (VALUES
                    ('Mercado'), ('Moradia'), ('Contas da casa'), ('Transporte'), ('Saúde'), ('Educação'),
                    ('Restaurantes'), ('Lazer'), ('Compras'), ('Assinaturas'), ('Pets'), ('Outros')
                ) AS d(name)
                WHERE NOT EXISTS (
                    SELECT 1 FROM monetra.category c
                    WHERE c.workspace_id = w.id AND c.name_normalized = lower(d.name)
                );
                """);
        }

        /// <inheritdoc />
        /// <remarks>Não desfaz: as categorias podem já estar em uso nos lançamentos.</remarks>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
