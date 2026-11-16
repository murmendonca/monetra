namespace Monetra.Domain.Shared;

public static class MonthMath
{
    /// <summary>Quantidade de meses de <paramref name="from"/> até <paramref name="to"/> (ambos dia 1).</summary>
    public static int MonthsBetween(DateOnly from, DateOnly to) =>
        (to.Year - from.Year) * 12 + (to.Month - from.Month);

    public static DateOnly FirstDay(int year, int month) => new(year, month, 1);
}
