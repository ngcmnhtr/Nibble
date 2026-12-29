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

        // Round everyone down, then give the missing units to the groups that lost the most.
        // That way the list adds up to the rounded total.
        var missing = (int)(Money.RoundToWhole(total) - groups.Sum(g => WholeBelow(g.Cents)));
        var roundedUp = groups.OrderByDescending(g => Money.Trim(g.Cents) % 100).Take(missing).Select(g => g.Name).ToHashSet();

        return groups
            .Select(g =>
            {
                var whole = WholeBelow(g.Cents) + (roundedUp.Contains(g.Name) ? 1 : 0);
                return new GroupTotal
                {
                    Name = g.Name,
                    MonthlyText = Money.FormatWhole(whole == 0 ? Math.Min(g.Cents, 1) : whole * 100, currency),
                    Share = total == 0 ? 0 : (double)(g.Cents / total)
                };
            })
            .ToList();
    }

    private static decimal WholeBelow(decimal cents) => decimal.Floor(Money.Trim(cents) / 100);
}
