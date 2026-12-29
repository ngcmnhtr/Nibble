using System.Globalization;

namespace Nibble.Tests;

public class MoneyTests
{
    [Theory]
    [InlineData(1299, "USD", "$12.99")]
    [InlineData(950, "EUR", "€9.50")]
    [InlineData(120000, "JPY", "¥1,200")]
    [InlineData(1300000, "VND", "₫13,000")]
    public void Prices_use_each_currencys_symbol_and_decimals(int cents, string currency, string expected) =>
        Assert.Equal(expected, Money.Format(cents, currency));

    [Theory]
    [InlineData(3986, "$40")]
    [InlineData(1050, "$11")]
    [InlineData(1049, "$10")]
    [InlineData(49, "<$1")]
    [InlineData(0, "$0")]
    public void Totals_are_rounded_but_never_hide_a_small_cost(int cents, string expected) =>
        Assert.Equal(expected, Money.FormatWhole(cents, "USD"));

    [Fact]
    public void Endless_decimals_do_not_round_the_wrong_way()
    {
        // Three yearly prices of $10 cost exactly $2.50 a month, but decimals give 2.49999...
        var monthly = Enumerable.Repeat(1000 / 12m, 3).Sum();

        Assert.True(monthly < 250);
        Assert.Equal("$3", Money.FormatWhole(monthly, "USD"));
    }

    [Fact]
    public void Rounded_parts_always_add_up_to_the_rounded_total()
    {
        var random = new Random(1);
        for (var i = 0; i < 2000; i++)
        {
            var parts = Enumerable.Range(0, random.Next(1, 9)).Select(_ => random.Next(0, 200_000) / 12m).ToList();

            var shown = Money.FormatParts(parts, "USD")
                .Sum(text => text.StartsWith('<') ? 0 : decimal.Parse(text, NumberStyles.Currency));

            Assert.Equal(Money.RoundToWhole(parts.Sum()), shown);
        }
    }
}
