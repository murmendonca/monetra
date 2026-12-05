using Monetra.Domain.Entities;

namespace Monetra.Application.Services;

/// <summary>
/// Lançamentos avulsos que repetem um outro nos meses seguintes (ex.: "Internet" ou "Salário" que vieram da planilha
/// mês a mês, sem ser um fixo): mesmo grupo e mesma descrição, em mês aberto depois dele e ainda não pagos.
/// </summary>
public static class FollowingCopies
{
    public static IEnumerable<Entry> Find(IEnumerable<Month> months, DateOnly after, int groupId, string description, int exceptEntryId) =>
        months
            .Where(m => m.Reference > after && !m.IsClosed)
            .OrderBy(m => m.Reference)
            .SelectMany(m => m.Entries)
            .Where(e => e.Id != exceptEntryId && !e.IsGenerated && !e.IsPaid && e.GroupId == groupId &&
                        string.Equals(e.Description.Trim(), description.Trim(), StringComparison.OrdinalIgnoreCase));
}
