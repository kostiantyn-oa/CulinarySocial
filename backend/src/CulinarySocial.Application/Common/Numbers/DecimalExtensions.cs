namespace CulinarySocial.Application.Common.Numbers;

public static class DecimalExtensions
{
    /// <summary>
    /// Прибирає хвостові нулі: колонка numeric(12,3) повертає 200.000, а в JSON потрібно 200.
    /// Ділення на 1.000…0m зменшує масштаб decimal до мінімального без зміни значення.
    /// </summary>
    public static decimal Trim(this decimal value) => value / 1.000000000000000000000000000000000m;

    public static decimal? Trim(this decimal? value) => value?.Trim();
}
