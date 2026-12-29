using Microsoft.Data.SqlClient;

namespace Nibble;

public class SubscriptionStore
{
    private const string ConnectionString =
        @"Server=VIVIAN\SQLEXPRESS;Database=Nibble;Integrated Security=true;Encrypt=true;TrustServerCertificate=true;";

    public List<Subscription> GetSubscriptions(int userId)
    {
        var list = new List<Subscription>();

        using var connection = new SqlConnection(ConnectionString);
        connection.Open();

        using var command = new SqlCommand(
            @"SELECT SubscriptionId, UserId, CategoryId, Name, PriceCents,
                 CycleMonths, FirstChargeDate, WarnDays, CancelledOn
          FROM Subscriptions
          WHERE UserId = @UserId AND CancelledOn IS NULL;", connection);
        command.Parameters.AddWithValue("@UserId", userId);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Subscription
            {
                SubscriptionId = reader.GetInt32(0),
                UserId = reader.GetInt32(1),
                CategoryId = reader.GetInt32(2),
                Name = reader.GetString(3),
                PriceCents = reader.GetInt32(4),
                CycleMonths = reader.GetInt32(5),
                FirstChargeDate = DateOnly.FromDateTime(reader.GetDateTime(6)),
                WarnDays = reader.GetInt32(7),
                CancelledOn = reader.IsDBNull(8) ? null : DateOnly.FromDateTime(reader.GetDateTime(8))
            });
        }

        return list;
    }

    public bool CancelSubscription(int subscriptionId, int userId)
    {
        using var connection = new SqlConnection(ConnectionString);
        connection.Open();

        using var command = new SqlCommand(
            @"UPDATE Subscriptions
          SET CancelledOn = @CancelledOn
          WHERE SubscriptionId = @SubscriptionId AND UserId = @UserId
            AND CancelledOn IS NULL;", connection);

        command.Parameters.AddWithValue("@CancelledOn", DateTime.Today);
        command.Parameters.AddWithValue("@SubscriptionId", subscriptionId);
        command.Parameters.AddWithValue("@UserId", userId);

        return command.ExecuteNonQuery() == 1;
    }

    public List<Category> GetCategories()
    {
        var list = new List<Category>();

        using var connection = new SqlConnection(ConnectionString);
        connection.Open();

        using var command = new SqlCommand(
            "SELECT CategoryId, Name FROM Categories ORDER BY Name;", connection);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new Category
            {
                CategoryId = reader.GetInt32(0),
                Name = reader.GetString(1)
            });
        }

        return list;
    }

    public void AddSubscription(Subscription subscription, int userId)
    {
        using var connection = new SqlConnection(ConnectionString);
        connection.Open();

        using var command = new SqlCommand(
            @"INSERT INTO Subscriptions
                 (UserId, CategoryId, Name, PriceCents, CycleMonths, FirstChargeDate, WarnDays)
          VALUES (@UserId, @CategoryId, @Name, @PriceCents, @CycleMonths, @FirstChargeDate, @WarnDays);",
            connection);
        command.Parameters.AddWithValue("@UserId", userId);
        AddFieldParameters(command, subscription);

        command.ExecuteNonQuery();
    }

    // Returns false if the row is missing, cancelled or belongs to someone else.
    public bool UpdateSubscription(Subscription subscription, int userId)
    {
        using var connection = new SqlConnection(ConnectionString);
        connection.Open();

        using var command = new SqlCommand(
            @"UPDATE Subscriptions
          SET CategoryId = @CategoryId, Name = @Name, PriceCents = @PriceCents,
              CycleMonths = @CycleMonths, FirstChargeDate = @FirstChargeDate, WarnDays = @WarnDays
          WHERE SubscriptionId = @SubscriptionId AND UserId = @UserId
            AND CancelledOn IS NULL;", connection);
        command.Parameters.AddWithValue("@SubscriptionId", subscription.SubscriptionId);
        command.Parameters.AddWithValue("@UserId", userId);
        AddFieldParameters(command, subscription);

        return command.ExecuteNonQuery() == 1;
    }

    // The fields the add and edit form fills in.
    private static void AddFieldParameters(SqlCommand command, Subscription subscription)
    {
        command.Parameters.AddWithValue("@CategoryId", subscription.CategoryId);
        command.Parameters.AddWithValue("@Name", subscription.Name);
        command.Parameters.AddWithValue("@PriceCents", subscription.PriceCents);
        command.Parameters.AddWithValue("@CycleMonths", subscription.CycleMonths);
        command.Parameters.AddWithValue("@FirstChargeDate", subscription.FirstChargeDate);
        command.Parameters.AddWithValue("@WarnDays", subscription.WarnDays);
    }
}
