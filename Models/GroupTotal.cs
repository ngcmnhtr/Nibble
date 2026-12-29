namespace Nibble;

/// <summary>
/// What one group, such as a category or a payment method, costs in a typical month.
/// </summary>
public class GroupTotal
{
    public string Name { get; init; } = "";
    public string MonthlyText { get; init; } = "";
    public double Share { get; init; } // Part of the whole, from 0 to 1.

    // Biggest first, in one currency. Subscriptions with no exchange rate yet are left out.
    public static List<GroupTotal> From(IEnumerable<Subscription> subscriptions, Func<Subscription, string> groupBy,
        ExchangeRates rates, string currency)
    {
        var groups = subscriptions
            .Select(s => (Group: groupBy(s), Cents: rates.Convert(s.MonthlyCents, s.Currency, currency)))
            .Where(s => s.Cents is not null)
            .GroupBy(s => s.Group)
            .Select(g => (Name: g.Key, Cents: g.Sum(s => s.Cents!.Value)))
            .OrderByDescending(g => g.Cents)
            .ThenBy(g => g.Name)
            .ToList();
        var total = groups.Sum(g => g.Cents);
        var texts = Money.FormatParts(groups.Select(g => g.Cents).ToList(), currency);

        return groups
            .Select((g, i) => new GroupTotal
            {
                Name = g.Name,
                MonthlyText = texts[i],
                Share = total == 0 ? 0 : (double)(g.Cents / total)
            })
            .ToList();
    }
}
