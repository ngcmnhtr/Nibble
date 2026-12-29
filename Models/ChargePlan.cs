namespace Nibble;

/// <summary>
/// Every charge in the next five weeks, in order. Subscriptions charged after that come last, once each.
/// </summary>
public class ChargePlan
{
    private const int WeekCount = 5;

    public List<Charge> Charges { get; } = [];
    public DateOnly LastDay { get; }
    public string TotalText { get; } = "";

    public ChargePlan(List<Subscription> subscriptions, DateOnly today, ExchangeRates rates, string currency)
    {
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        LastDay = monday.AddDays(WeekCount * 7 - 1);

        decimal? YearlyCents(Subscription s) => rates.Convert(s.YearlyCents, s.Currency, currency);
        var highest = subscriptions.Max(YearlyCents) ?? 0;

        void Add(IEnumerable<(Subscription Subscription, DateOnly Date)> charges, ChargeWeek week)
        {
            foreach (var (s, date) in charges.OrderBy(c => c.Date).ThenBy(c => c.Subscription.Name))
            {
                var isRepeat = date != s.GetNextCharge(today);
                var warning = isRepeat ? null : s.GetWarning(today);
                var yearly = isRepeat ? null : YearlyCents(s);
                var dateText = GetDateText(date, today);
                Charges.Add(new Charge
                {
                    Subscription = s,
                    Date = date,
                    Week = week,
                    DateText = dateText,
                    IsSoon = warning is not null,
                    IsRepeat = isRepeat,
                    Note = warning is not null && date == s.FirstChargeDate ? "First charge" : "",
                    YearText = yearly is null ? "" : Money.FormatWhole(yearly.Value, currency),
                    YearShare = yearly is null || highest == 0 ? 0 : (double)(yearly.Value / highest),
                    Description = warning ?? $"{s.Name}: {dateText}, {s.PriceText}"
                });
            }
            if (Charges.Count > 0) Charges[^1].IsLastInWeek = true;
        }

        var weeks = new List<ChargeWeek>();
        var totals = new List<decimal>();
        for (var i = 0; i < WeekCount; i++)
        {
            var start = monday.AddDays(i * 7);
            var end = start.AddDays(6);
            var charges = subscriptions
                .SelectMany(s => s.GetCharges(start < today ? today : start, end).Select(date => (s, date)))
                .ToList();
            if (charges.Count == 0) continue;

            var week = new ChargeWeek { Label = i == 0 ? "This week" : GetWeekLabel(start, end) };
            Add(charges, week);

            // A week where nothing can be converted yet shows no total.
            var known = charges.Select(c => rates.Convert(c.s.PriceCents, c.s.Currency, currency)).OfType<decimal>().ToList();
            if (known.Count == 0) continue;
            weeks.Add(week);
            totals.Add(known.Sum());
        }

        var texts = Money.FormatParts(totals, currency);
        for (var i = 0; i < weeks.Count; i++) weeks[i].TotalText = texts[i];
        TotalText = Money.FormatWhole(totals.Sum(), currency);

        Add(subscriptions.Select(s => (s, s.GetNextCharge(today))).Where(c => c.Item2 > LastDay),
            new ChargeWeek { Label = "Later" });
    }

    private static string GetDateText(DateOnly date, DateOnly today) => (date.DayNumber - today.DayNumber) switch
    {
        0 => "Today",
        1 => "Tomorrow",
        < 180 => date.ToString("ddd, MMM d"),
        _ => date.ToString("MMM d, yyyy")
    };

    // Jan 4–10, or Jan 29–Feb 4.
    private static string GetWeekLabel(DateOnly start, DateOnly end) =>
        $"{start:MMM d}–{(start.Month == end.Month ? end.Day.ToString() : end.ToString("MMM d"))}";
}
