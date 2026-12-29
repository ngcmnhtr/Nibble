namespace Nibble.Tests;

public class SubscriptionTests
{
    private static Subscription Monthly(string firstCharge) => new()
    {
        Name = "Music", PriceCents = 1299, CycleMonths = 1, WarnDays = 3, FirstChargeDate = DateOnly.Parse(firstCharge)
    };

    [Theory]
    [InlineData("2027-01-10", "2027-01-31")] // Still ahead.
    [InlineData("2027-01-31", "2027-01-31")] // Today counts.
    [InlineData("2027-02-01", "2027-02-28")] // A shorter month.
    [InlineData("2027-03-01", "2027-03-31")] // Back to the 31st, not stuck on the 28th.
    [InlineData("2028-02-01", "2028-02-29")] // A leap year.
    public void A_subscription_from_the_31st_uses_the_last_day_of_shorter_months(string today, string expected) =>
        Assert.Equal(DateOnly.Parse(expected), Monthly("2027-01-31").GetNextCharge(DateOnly.Parse(today)));

    [Theory]
    [InlineData("2029-01-01", "2029-02-28")]
    [InlineData("2032-01-01", "2032-02-29")]
    public void A_yearly_subscription_from_a_leap_day_returns_to_it(string today, string expected)
    {
        var subscription = Monthly("2028-02-29");
        subscription.CycleMonths = 12;

        Assert.Equal(DateOnly.Parse(expected), subscription.GetNextCharge(DateOnly.Parse(today)));
    }

    [Fact]
    public void Every_charge_in_a_period_is_listed_once()
    {
        var charges = Monthly("2027-01-31").GetCharges(new DateOnly(2027, 1, 1), new DateOnly(2027, 4, 30));

        Assert.Equal([new(2027, 1, 31), new(2027, 2, 28), new(2027, 3, 31), new(2027, 4, 30)], charges);
    }

    [Theory]
    [InlineData("2027-02-24", null)] // Four days ahead is too early for a three-day warning.
    [InlineData("2027-02-25", "Music: next charge in 3 days, Feb 28, $12.99")]
    [InlineData("2027-02-27", "Music: next charge tomorrow, Feb 28, $12.99")]
    [InlineData("2027-02-28", "Music: next charge today, Feb 28, $12.99")]
    [InlineData("2027-01-30", "Music: first charge tomorrow, Jan 31, $12.99")] // Such as a free trial ending.
    public void Warnings_start_the_chosen_number_of_days_before(string today, string? expected) =>
        Assert.Equal(expected, Monthly("2027-01-31").GetWarning(DateOnly.Parse(today)));
}
