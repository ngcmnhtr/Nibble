namespace Nibble;

/// <summary>
/// A currency Nibble can use. Symbols are all different, so $ always means US dollars.
/// </summary>
public record Currency(string Code, string Symbol, int Decimals = 2)
{
    public const string Default = "USD";

    public static readonly List<Currency> All =
    [
        new("USD", "$"), new("EUR", "€"), new("GBP", "£"), new("CAD", "CA$"), new("AUD", "A$"),
        new("NZD", "NZ$"), new("CHF", "CHF "), new("JPY", "¥", 0), new("CNY", "CN¥"), new("HKD", "HK$"),
        new("SGD", "S$"), new("KRW", "₩", 0), new("INR", "₹"), new("VND", "₫", 0), new("THB", "฿"),
        new("PHP", "₱"), new("MYR", "RM"), new("IDR", "Rp", 0), new("SEK", "SEK "), new("NOK", "NOK "),
        new("DKK", "DKK "), new("PLN", "PLN "), new("BRL", "R$"), new("MXN", "MX$")
    ];

    // What dropdowns show, such as "CAD CA$".
    public string Label => Symbol.Trim() == Code ? Code : $"{Code} {Symbol}";

    public static Currency Get(string code) => All.Find(c => c.Code == code) ?? new(code, code + " ");
}
