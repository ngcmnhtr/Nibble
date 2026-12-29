using System.IO;
using Microsoft.Data.Sqlite;

namespace Nibble;

public class SubscriptionStore
{
    // One file per Windows user. Nibble creates it the first time it is needed.
    public static readonly string DefaultPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nibble", "Nibble.db");

    private static readonly Lock SetupLock = new();

    private readonly string filePath;
    private readonly string connectionString;
    private bool isReady;

    public SubscriptionStore() : this(DefaultPath) { }

    // Tests pass their own file, so they never touch the real list.
    public SubscriptionStore(string filePath)
    {
        this.filePath = filePath;
        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = filePath,
            ForeignKeys = true,
            DefaultTimeout = 5 // Seconds to wait if something else is using the file.
        }.ConnectionString;
    }

    private SqliteConnection Open()
    {
        lock (SetupLock)
        {
            if (!isReady)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                using var setup = Connect();
                CreateTables(setup);
                isReady = true;
            }
        }

        return Connect();
    }

    private SqliteConnection Connect()
    {
        var connection = new SqliteConnection(connectionString);
        connection.Open();

        // Makes a save wait its turn, for up to 5 seconds, while something else is reading.
        using var command = new SqliteCommand("PRAGMA busy_timeout = 5000;", connection);
        command.ExecuteNonQuery();
        return connection;
    }

    // Runs Database.sql, which is built into the app. It only adds what is missing.
    private static void CreateTables(SqliteConnection connection)
    {
        using var script = typeof(SubscriptionStore).Assembly.GetManifestResourceStream("Nibble.Database.sql")!;
        using var reader = new StreamReader(script);
        using var transaction = connection.BeginTransaction();
        using var command = new SqliteCommand(reader.ReadToEnd(), connection, transaction);
        command.ExecuteNonQuery();
        transaction.Commit();
    }

    // Something with the same name or key is already there.
    private static bool IsDuplicate(SqliteException ex) => ex.SqliteExtendedErrorCode == 2067;

    public List<Subscription> GetSubscriptions(int userId)
    {
        var list = new List<Subscription>();

        using var connection = Open();

        using var command = new SqliteCommand(
            @"SELECT s.SubscriptionId, s.UserId, s.CategoryId, s.Name, s.PriceCents,
                 s.CycleMonths, s.FirstChargeDate, s.WarnDays, s.CancelledOn, c.Name,
                 s.Currency, s.PaidWith
          FROM Subscriptions s
          JOIN Categories c ON c.CategoryId = s.CategoryId
          WHERE s.UserId = @UserId AND s.CancelledOn IS NULL;", connection);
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
                FirstChargeDate = reader.GetFieldValue<DateOnly>(6),
                WarnDays = reader.GetInt32(7),
                CancelledOn = reader.IsDBNull(8) ? null : reader.GetFieldValue<DateOnly>(8),
                CategoryName = reader.GetString(9),
                Currency = reader.GetString(10),
                PaidWith = reader.IsDBNull(11) ? null : reader.GetString(11)
            });
        }

        return list;
    }

    public bool CancelSubscription(int subscriptionId, int userId)
    {
        using var connection = Open();

        using var command = new SqliteCommand(
            @"UPDATE Subscriptions
          SET CancelledOn = @CancelledOn
          WHERE SubscriptionId = @SubscriptionId AND UserId = @UserId
            AND CancelledOn IS NULL;", connection);

        command.Parameters.AddWithValue("@CancelledOn", DateOnly.FromDateTime(DateTime.Today));
        command.Parameters.AddWithValue("@SubscriptionId", subscriptionId);
        command.Parameters.AddWithValue("@UserId", userId);

        return command.ExecuteNonQuery() == 1;
    }

    // Undoes a cancel.
    public bool RestoreSubscription(int subscriptionId, int userId)
    {
        using var connection = Open();

        using var command = new SqliteCommand(
            @"UPDATE Subscriptions
          SET CancelledOn = NULL
          WHERE SubscriptionId = @SubscriptionId AND UserId = @UserId
            AND CancelledOn IS NOT NULL;", connection);
        command.Parameters.AddWithValue("@SubscriptionId", subscriptionId);
        command.Parameters.AddWithValue("@UserId", userId);

        return command.ExecuteNonQuery() == 1;
    }

    public List<Category> GetCategories()
    {
        var list = new List<Category>();

        using var connection = Open();

        using var command = new SqliteCommand(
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

    // Returns the new ID. The same request key never adds a second row; it returns the first one's ID.
    public int AddSubscription(Subscription subscription, int userId, Guid requestKey)
    {
        using var connection = Open();

        using var command = new SqliteCommand(
            @"INSERT INTO Subscriptions
                 (UserId, CategoryId, Name, PriceCents, CycleMonths, FirstChargeDate, WarnDays,
                  Currency, PaidWith, RequestKey)
          VALUES (@UserId, @CategoryId, @Name, @PriceCents, @CycleMonths, @FirstChargeDate, @WarnDays,
                  @Currency, @PaidWith, @RequestKey);
          SELECT last_insert_rowid();",
            connection);
        command.Parameters.AddWithValue("@UserId", userId);
        command.Parameters.AddWithValue("@RequestKey", requestKey);
        AddFieldParameters(command, subscription);

        try
        {
            return (int)(long)command.ExecuteScalar()!;
        }
        catch (SqliteException ex) when (IsDuplicate(ex)) // An earlier try already saved it.
        {
            using var find = new SqliteCommand(
                "SELECT SubscriptionId FROM Subscriptions WHERE RequestKey = @RequestKey AND UserId = @UserId;", connection);
            find.Parameters.AddWithValue("@RequestKey", requestKey);
            find.Parameters.AddWithValue("@UserId", userId);
            return (int)(long)find.ExecuteScalar()!;
        }
    }

    // Returns false if the row is missing, cancelled or belongs to someone else.
    public bool UpdateSubscription(Subscription subscription, int userId)
    {
        using var connection = Open();

        using var command = new SqliteCommand(
            @"UPDATE Subscriptions
          SET CategoryId = @CategoryId, Name = @Name, PriceCents = @PriceCents,
              CycleMonths = @CycleMonths, FirstChargeDate = @FirstChargeDate, WarnDays = @WarnDays,
              Currency = @Currency, PaidWith = @PaidWith
          WHERE SubscriptionId = @SubscriptionId AND UserId = @UserId
            AND CancelledOn IS NULL;", connection);
        command.Parameters.AddWithValue("@SubscriptionId", subscription.SubscriptionId);
        command.Parameters.AddWithValue("@UserId", userId);
        AddFieldParameters(command, subscription);

        return command.ExecuteNonQuery() == 1;
    }

    // The fields the add and edit form fills in.
    private static void AddFieldParameters(SqliteCommand command, Subscription subscription)
    {
        command.Parameters.AddWithValue("@CategoryId", subscription.CategoryId);
        command.Parameters.AddWithValue("@Name", subscription.Name);
        command.Parameters.AddWithValue("@PriceCents", subscription.PriceCents);
        command.Parameters.AddWithValue("@CycleMonths", subscription.CycleMonths);
        command.Parameters.AddWithValue("@FirstChargeDate", subscription.FirstChargeDate);
        command.Parameters.AddWithValue("@WarnDays", subscription.WarnDays);
        command.Parameters.AddWithValue("@Currency", subscription.Currency);
        command.Parameters.AddWithValue("@PaidWith", (object?)subscription.PaidWith ?? DBNull.Value);
    }

    // Returns the new user's ID, or null if the username is taken.
    public int? AddUser(string username, byte[] passwordHash, byte[] passwordSalt)
    {
        using var connection = Open();

        using var command = new SqliteCommand(
            @"INSERT INTO Users (Username, PasswordHash, PasswordSalt)
          VALUES (@Username, @PasswordHash, @PasswordSalt);
          SELECT last_insert_rowid();", connection);
        command.Parameters.AddWithValue("@Username", username);
        command.Parameters.AddWithValue("@PasswordHash", passwordHash);
        command.Parameters.AddWithValue("@PasswordSalt", passwordSalt);

        try
        {
            return (int)(long)command.ExecuteScalar()!;
        }
        catch (SqliteException ex) when (IsDuplicate(ex)) // Breaks the unique rule on Username.
        {
            return null;
        }
    }

    // Returns null if there's no such user.
    public UserLogin? GetLogin(string username)
    {
        using var connection = Open();

        using var command = new SqliteCommand(
            @"SELECT UserId, PasswordHash, PasswordSalt,
                 CASE WHEN LockedUntil > strftime('%Y-%m-%d %H:%M:%f', 'now') THEN 1 ELSE 0 END
          FROM Users
          WHERE Username = @Username;", connection);
        command.Parameters.AddWithValue("@Username", username);

        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;

        return new UserLogin
        {
            UserId = reader.GetInt32(0),
            PasswordHash = reader.IsDBNull(1) ? null : reader.GetFieldValue<byte[]>(1),
            PasswordSalt = reader.IsDBNull(2) ? null : reader.GetFieldValue<byte[]>(2),
            IsLocked = reader.GetInt32(3) == 1
        };
    }

    // The 5th wrong password locks the account for 15 minutes and starts the count again.
    public void RecordFailedLogin(int userId)
    {
        using var connection = Open();

        using var command = new SqliteCommand(
            @"UPDATE Users
          SET FailedLogins = CASE WHEN FailedLogins >= 4 THEN 0 ELSE FailedLogins + 1 END,
              LockedUntil = CASE WHEN FailedLogins >= 4
                                 THEN strftime('%Y-%m-%d %H:%M:%f', 'now', '+15 minutes') ELSE LockedUntil END
          WHERE UserId = @UserId;", connection);
        command.Parameters.AddWithValue("@UserId", userId);

        command.ExecuteNonQuery();
    }

    public void ResetFailedLogins(int userId)
    {
        using var connection = Open();

        using var command = new SqliteCommand(
            "UPDATE Users SET FailedLogins = 0, LockedUntil = NULL WHERE UserId = @UserId;", connection);
        command.Parameters.AddWithValue("@UserId", userId);

        command.ExecuteNonQuery();
    }

    // The currency a user sees totals in.
    public string GetMainCurrency(int userId)
    {
        using var connection = Open();

        using var command = new SqliteCommand("SELECT MainCurrency FROM Users WHERE UserId = @UserId;", connection);
        command.Parameters.AddWithValue("@UserId", userId);

        return (string)command.ExecuteScalar()!;
    }

    public bool SetMainCurrency(int userId, string currency)
    {
        using var connection = Open();

        using var command = new SqliteCommand(
            "UPDATE Users SET MainCurrency = @Currency WHERE UserId = @UserId;", connection);
        command.Parameters.AddWithValue("@Currency", currency);
        command.Parameters.AddWithValue("@UserId", userId);

        return command.ExecuteNonQuery() == 1;
    }

    // The last rates Nibble downloaded. Everyone shares them.
    public ExchangeRates GetExchangeRates()
    {
        var perEuro = new Dictionary<string, decimal>();
        DateTime? oldest = null;

        using var connection = Open();

        using var command = new SqliteCommand("SELECT Currency, PerEuro, FetchedAt FROM ExchangeRates;", connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            perEuro[reader.GetString(0)] = reader.GetDecimal(1);
            var fetchedAt = DateTime.SpecifyKind(reader.GetDateTime(2), DateTimeKind.Utc);
            if (oldest is null || fetchedAt < oldest) oldest = fetchedAt;
        }

        return new ExchangeRates(perEuro, oldest);
    }

    // Replaces all the rates together, so old and new ones never mix.
    public void SaveExchangeRates(Dictionary<string, decimal> perEuro, DateTime fetchedAtUtc)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();

        using (var clear = new SqliteCommand("DELETE FROM ExchangeRates;", connection, transaction))
            clear.ExecuteNonQuery();

        foreach (var (currency, rate) in perEuro)
        {
            using var command = new SqliteCommand(
                "INSERT INTO ExchangeRates (Currency, PerEuro, FetchedAt) VALUES (@Currency, @PerEuro, @FetchedAt);",
                connection, transaction);
            command.Parameters.AddWithValue("@Currency", currency);
            command.Parameters.AddWithValue("@PerEuro", rate);
            command.Parameters.AddWithValue("@FetchedAt", fetchedAtUtc);
            command.ExecuteNonQuery();
        }

        transaction.Commit();
    }
}
