using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Data.Sqlite;

namespace Nibble.Tests;

internal static class TestSetup
{
    // Dates and amounts are written the same way on every computer.
    [ModuleInitializer]
    internal static void UseOneCulture() =>
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = new CultureInfo("en-US");
}

/// <summary>
/// Gives every test its own empty data file, and deletes it afterwards.
/// </summary>
public abstract class DatabaseTest : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "Nibble.Tests", Guid.NewGuid().ToString("N"));

    protected string FilePath => Path.Combine(folder, "Nibble.db");
    protected SubscriptionStore Store { get; }

    protected DatabaseTest() => Store = new SubscriptionStore(FilePath);

    protected int AddUser(string name) => Store.AddUser(name, [1], [2])!.Value;

    protected static Subscription NewSubscription(string name = "Music") => new()
    {
        CategoryId = 1,
        Name = name,
        PriceCents = 1299,
        CycleMonths = 1,
        FirstChargeDate = new DateOnly(2027, 1, 31),
        WarnDays = 3
    };

    protected void RunSql(string sql)
    {
        using var connection = new SqliteConnection($"Data Source={FilePath}");
        connection.Open();
        using var command = new SqliteCommand(sql, connection);
        command.ExecuteNonQuery();
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        GC.SuppressFinalize(this);
    }
}
