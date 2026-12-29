namespace Nibble;

/// <summary>
/// What one category costs in a typical month.
/// </summary>
public class CategoryTotal
{
    public string Name { get; init; } = "";
    public decimal MonthlyCents { get; init; }
    public double Share { get; init; } // Part of the whole, from 0 to 1.
    public string MonthlyText => Money.Format(MonthlyCents);

    // Biggest first. Each category is rounded to a whole cent, so the list adds up to the total shown.
    public static List<CategoryTotal> FromSubscriptions(IEnumerable<Subscription> subscriptions)
    {
        var totals = subscriptions
            .GroupBy(s => s.CategoryName)
            .Select(g => (Name: g.Key,
                Cents: Math.Round(g.Sum(s => s.MonthlyCents), MidpointRounding.AwayFromZero)))
            .ToList();
        var whole = totals.Sum(t => t.Cents);

        return totals
            .OrderByDescending(t => t.Cents)
            .ThenBy(t => t.Name)
            .Select(t => new CategoryTotal
            {
                Name = t.Name,
                MonthlyCents = t.Cents,
                Share = whole == 0 ? 0 : (double)(t.Cents / whole)
            })
            .ToList();
    }
}
