using Microsoft.Data.SqlClient;

namespace Nibble;

public class SubscriptionStore
{
    private const string ConnectionString =
        @"Server=VIVIAN\SQLEXPRESS;Database=Nibble;Integrated Security=true;Encrypt=true;TrustServerCertificate=true;";

    public int CountSubscriptions()
    {
        using var connection = new SqlConnection(ConnectionString);
        connection.Open();

        using var command = new SqlCommand("SELECT COUNT(*) FROM Subscriptions;", connection);
        return (int)command.ExecuteScalar();
    }

    public List<Subscription> GetSubscriptions(int userId)
    {
        var list = new List<Subscription>();

        using var connection = new SqlConnection(ConnectionString);
        connection.Open();

        using var command = new SqlCommand(
            @"SELECT SubscriptionId, UserId, CategoryId, Name, PriceCents,
                 CycleMonths, FirstChargeDate, WarnDays, CancelledOn
          FROM Subscriptions
          WHERE UserId = @UserId;", connection);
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
}