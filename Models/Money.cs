namespace Nibble;

/// <summary>
/// Amounts are always hundredths, also for currencies without cents: 120000 is ¥1,200.
/// </summary>
public static class Money
{
    // 1299 in USD becomes $12.99.
    public static string Format(decimal cents, string currencyCode)
    {
        var currency = Currency.Get(currencyCode);
        return currency.Symbol + (cents / 100m).ToString("N" + currency.Decimals);
    }

    // For totals: 3986 in USD becomes $40, and anything that would show as nothing becomes <$1.
    public static string FormatWhole(decimal cents, string currencyCode)
    {
        var symbol = Currency.Get(currencyCode).Symbol;
        var whole = RoundToWhole(cents);
        return whole == 0 && cents > 0 ? $"<{symbol}1" : $"{symbol}{whole:N0}";
    }

    public static decimal RoundToWhole(decimal cents) => Math.Round(Trim(cents) / 100m, MidpointRounding.AwayFromZero);

    // A yearly price split over 12 months can have endless decimals. Without this, 49.99999... would round down.
    public static decimal Trim(decimal cents) => Math.Round(cents, 6);

    // Whole amounts that add up to the rounded total: round everyone down,
    // then give the missing units to the amounts that lost the most.
    public static List<string> FormatParts(List<decimal> cents, string currencyCode)
    {
        static decimal WholeBelow(decimal c) => decimal.Floor(Trim(c) / 100);

        var missing = (int)(RoundToWhole(cents.Sum()) - cents.Sum(WholeBelow));
        var roundedUp = Enumerable.Range(0, cents.Count)
            .OrderByDescending(i => Trim(cents[i]) % 100).Take(missing).ToHashSet();

        return cents.Select((c, i) =>
        {
            var whole = WholeBelow(c) + (roundedUp.Contains(i) ? 1 : 0);
            return FormatWhole(whole == 0 ? Math.Min(c, 1) : whole * 100, currencyCode);
        }).ToList();
    }
}
