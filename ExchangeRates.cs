namespace Nibble;

/// <summary>
/// How much of each currency one euro buys, and when Nibble got the rates.
/// </summary>
public class ExchangeRates(Dictionary<string, decimal> perEuro, DateTime? fetchedAtUtc)
{
    public DateTime? FetchedAtUtc => fetchedAtUtc;

    // Goes through euros, so one list covers every pair. Returns null if a rate is missing.
    public decimal? Convert(decimal cents, string from, string to)
    {
        if (from == to) return cents;
        return RateFor(from) is { } fromRate && RateFor(to) is { } toRate ? cents / fromRate * toRate : null;
    }

    private decimal? RateFor(string code) =>
        code == "EUR" ? 1 : perEuro.TryGetValue(code, out var rate) ? rate : null;
}
