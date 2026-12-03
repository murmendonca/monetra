using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;

namespace Monetra.Application.Services;

/// <summary>Busca a categoria opcional informada num comando (nulo = sem categoria).</summary>
internal static class CategoryLookup
{
    public const string NotFound = "Categoria não encontrada.";

    /// <returns><c>Found</c> falso só quando um id foi informado e não existe no espaço.</returns>
    public static async Task<(bool Found, Category? Category)> FindAsync(
        ICategoryRepository repository, int workspaceId, int? categoryId, CancellationToken ct)
    {
        if (categoryId is not int id)
            return (true, null);

        var category = await repository.FindAsync(workspaceId, id, ct);
        return (category is not null, category);
    }
}
