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
}
