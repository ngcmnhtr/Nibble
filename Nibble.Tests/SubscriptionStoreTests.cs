using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.Data.Sqlite;

namespace Nibble.Tests;

public class SubscriptionStoreTests : DatabaseTest
{
    [Fact]
    public void The_file_is_created_on_first_use_with_categories()
    {
        Assert.False(File.Exists(FilePath));

        Assert.Equal(["Entertainment", "Tools"], Store.GetCategories().Select(c => c.Name));
        Assert.True(File.Exists(FilePath));
    }

    [Fact]
    public void Opening_the_same_file_again_keeps_the_data()
    {
        var user = AddUser("vy");
        Store.AddSubscription(NewSubscription(), user, Guid.NewGuid());

        var reopened = new SubscriptionStore(FilePath);

        Assert.Single(reopened.GetSubscriptions(user));
        Assert.Equal(2, reopened.GetCategories().Count);
    }

    [Fact]
    public void A_subscription_comes_back_exactly_as_it_was_saved()
    {
        var user = AddUser("vy");
        var saved = new Subscription
        {
            CategoryId = 2, Name = "It's; DROP TABLE Users--", PriceCents = 2_000_000_000, Currency = "VND",
            CycleMonths = 12, FirstChargeDate = new DateOnly(2028, 2, 29), WarnDays = 0, PaidWith = "PayPal"
        };

        saved.SubscriptionId = Store.AddSubscription(saved, user, Guid.NewGuid());
        saved.UserId = user;
        saved.CategoryName = "Tools";

        Assert.Equivalent(saved, Assert.Single(Store.GetSubscriptions(user)), strict: true);
    }

    [Fact]
    public void Saving_the_same_form_twice_adds_one_subscription()
    {
        var user = AddUser("vy");
        var requestKey = Guid.NewGuid();

        var first = Store.AddSubscription(NewSubscription(), user, requestKey);
        var second = Store.AddSubscription(NewSubscription(), user, requestKey);

        Assert.Equal(first, second);
        Assert.Single(Store.GetSubscriptions(user));
    }

    [Fact]
    public void Nobody_can_see_or_change_someone_elses_subscription()
    {
        var (owner, other) = (AddUser("owner"), AddUser("other"));
        var subscription = NewSubscription();
        subscription.SubscriptionId = Store.AddSubscription(subscription, owner, Guid.NewGuid());
        var changed = NewSubscription("Changed");
        changed.SubscriptionId = subscription.SubscriptionId;

        Assert.Empty(Store.GetSubscriptions(other));
        Assert.False(Store.UpdateSubscription(changed, other));
        Assert.False(Store.CancelSubscription(subscription.SubscriptionId, other));
        Assert.Equal("Music", Assert.Single(Store.GetSubscriptions(owner)).Name);

        Assert.True(Store.CancelSubscription(subscription.SubscriptionId, owner));
        Assert.False(Store.RestoreSubscription(subscription.SubscriptionId, other));
        Assert.Empty(Store.GetSubscriptions(owner));
    }

    [Fact]
    public void Cancelling_hides_a_subscription_until_it_is_restored()
    {
        var user = AddUser("vy");
        var id = Store.AddSubscription(NewSubscription(), user, Guid.NewGuid());

        Assert.True(Store.CancelSubscription(id, user));
        Assert.Empty(Store.GetSubscriptions(user));

        Assert.True(Store.RestoreSubscription(id, user));
        Assert.Single(Store.GetSubscriptions(user));
    }

    [Fact]
    public void A_category_that_does_not_exist_is_refused()
    {
        var user = AddUser("vy");
        var subscription = NewSubscription();
        subscription.CategoryId = 99;

        Assert.Throws<SqliteException>(() => Store.AddSubscription(subscription, user, Guid.NewGuid()));
    }

    [Fact]
    public void Exchange_rates_keep_every_digit_on_a_computer_that_writes_decimals_with_a_comma()
    {
        var before = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("vi-VN");
        try
        {
            Store.SaveExchangeRates(new() { ["VND"] = 27743.12345678m }, DateTime.UtcNow);

            Assert.Equal(27743.12345678m, Store.GetExchangeRates().Convert(1, "EUR", "VND"));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    // Saving used to fail now and then while something else was reading the file.
    [Fact]
    public async Task Saves_wait_their_turn_while_others_read()
    {
        var user = AddUser("vy");
        using var stop = new CancellationTokenSource();
        var readers = Enumerable.Range(0, 3).Select(_ => Task.Run(() =>
        {
            while (!stop.IsCancellationRequested) Store.GetSubscriptions(user);
        })).ToArray();

        var ids = new ConcurrentBag<int>();
        try
        {
            Parallel.For(0, 200, new ParallelOptions { MaxDegreeOfParallelism = 4 }, i =>
                ids.Add(Store.AddSubscription(NewSubscription($"Number {i}"), user, Guid.NewGuid())));
        }
        finally
        {
            stop.Cancel();
        }
        await Task.WhenAll(readers);

        Assert.Equal(200, ids.Distinct().Count());
        Assert.Equal(200, Store.GetSubscriptions(user).Count);
    }
}
