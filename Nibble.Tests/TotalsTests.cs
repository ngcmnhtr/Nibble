namespace Nibble.Tests;

public class TotalsTests
{
    private static readonly ExchangeRates Rates = new(new() { ["USD"] = 1.25m, ["VND"] = 25_000m }, DateTime.UtcNow);
    private static readonly ExchangeRates NoRates = new([], null);

    private static Subscription Make(string name, int cents, string firstCharge, int months = 1, string currency = "USD") =>
        new()
        {
            Name = name, PriceCents = cents, CycleMonths = months, Currency = currency, WarnDays = 3,
            FirstChargeDate = DateOnly.Parse(firstCharge), CategoryName = name
        };

    [Theory]
    [InlineData("EUR", "USD", 125)]
    [InlineData("USD", "EUR", 80)]
    [InlineData("USD", "VND", 2_000_000)] // Goes through euros.
    public void Any_two_currencies_convert(string from, string to, int expected) =>
        Assert.Equal(expected, Rates.Convert(100, from, to));

    [Fact]
    public void A_missing_rate_gives_no_amount_instead_of_a_wrong_one()
    {
        Assert.Null(Rates.Convert(100, "USD", "GBP"));
        Assert.Equal(100, NoRates.Convert(100, "GBP", "GBP"));
    }

    [Fact]
    public void Charges_are_grouped_by_week_and_later_ones_come_last()
    {
        var plan = new ChargePlan(
            [Make("Hosting", 9600, "2026-03-14", months: 12), Make("Films", 1599, "2026-05-30")],
            new DateOnly(2026, 12, 29), Rates, "USD");

        Assert.Equal(["This week: Films", "Jan 25–31: Films", "Later: Hosting"],
            plan.Charges.Select(c => $"{c.Week.Label}: {c.Subscription.Name}"));
        Assert.Equal(new DateOnly(2027, 1, 31), plan.LastDay);
        Assert.Equal("$32", plan.TotalText); // Two films. Hosting is after the five weeks.
    }

    [Fact]
    public void A_yearly_cost_shows_only_once_per_subscription()
    {
        var plan = new ChargePlan([Make("Films", 1599, "2026-05-30")], new DateOnly(2026, 12, 29), Rates, "USD");

        Assert.Equal(["$192", ""], plan.Charges.Select(c => c.YearText));
        Assert.Equal([false, true], plan.Charges.Select(c => c.IsRepeat));
    }

    [Fact]
    public void A_week_across_two_months_names_both()
    {
        var plan = new ChargePlan([Make("Films", 1599, "2027-04-01")], new DateOnly(2027, 3, 1), Rates, "USD");

        Assert.Equal("Mar 29–Apr 4", plan.Charges[0].Week.Label);
    }

    [Fact]
    public void A_week_without_rates_is_listed_without_a_total()
    {
        var plan = new ChargePlan([Make("News", 950, "2026-12-30", currency: "EUR")],
            new DateOnly(2026, 12, 29), NoRates, "USD");

        Assert.Equal("News", plan.Charges[0].Subscription.Name);
        Assert.Equal("", plan.Charges[0].Week.TotalText);
    }

    [Fact]
    public void Group_totals_are_biggest_first_and_leave_out_unknown_rates()
    {
        var groups = GroupTotal.From(
            [
                Make("Tools", 12_000, "2027-01-01", months: 12), Make("Films", 3000, "2027-01-01"),
                Make("News", 950, "2027-01-01", currency: "GBP")
            ],
            s => s.CategoryName, Rates, "USD");

        Assert.Equal(["Films $30", "Tools $10"], groups.Select(g => $"{g.Name} {g.MonthlyText}"));
        Assert.Equal([0.75, 0.25], groups.Select(g => g.Share));
    }
}
