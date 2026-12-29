using System.Text;

namespace Nibble.Tests;

public class AccountServiceTests : DatabaseTest
{
    private const string Password = "right-password";

    private readonly AccountService accounts;
    private readonly int userId;

    public AccountServiceTests()
    {
        accounts = new AccountService(Store);
        userId = accounts.CreateAccount("Vy", Password)!.Value;
    }

    private void FailToSignIn(int times)
    {
        for (var i = 0; i < times; i++) Assert.Null(accounts.SignIn("Vy", "wrong-password"));
    }

    [Fact]
    public void Only_the_right_name_and_password_sign_in()
    {
        Assert.Equal(userId, accounts.SignIn("Vy", Password));
        Assert.Null(accounts.SignIn("Vy", "wrong-password"));
        Assert.Null(accounts.SignIn("nobody", Password));
    }

    [Fact]
    public void Capitals_in_a_username_do_not_matter()
    {
        Assert.Null(accounts.CreateAccount("VY", "another-password"));
        Assert.Equal(userId, accounts.SignIn("vy", Password));
    }

    [Fact]
    public void The_password_itself_is_never_saved()
    {
        using var file = new FileStream(FilePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(file, Encoding.Latin1);

        Assert.DoesNotContain(Password, reader.ReadToEnd());
    }

    [Fact]
    public void The_same_password_gets_a_different_hash_each_time()
    {
        accounts.CreateAccount("Other", Password);

        Assert.NotEqual(Store.GetLogin("Vy")!.PasswordHash, Store.GetLogin("Other")!.PasswordHash);
    }

    [Fact]
    public void Four_wrong_passwords_do_not_lock_the_account()
    {
        FailToSignIn(4);
        Assert.Equal(userId, accounts.SignIn("Vy", Password));

        FailToSignIn(4); // The count started again.
        Assert.Equal(userId, accounts.SignIn("Vy", Password));
    }

    [Fact]
    public void Five_wrong_passwords_lock_the_account_for_15_minutes()
    {
        FailToSignIn(5);
        Assert.Null(accounts.SignIn("Vy", Password));

        RunSql("UPDATE Users SET LockedUntil = strftime('%Y-%m-%d %H:%M:%f', LockedUntil, '-14 minutes')");
        Assert.Null(accounts.SignIn("Vy", Password));

        RunSql("UPDATE Users SET LockedUntil = strftime('%Y-%m-%d %H:%M:%f', LockedUntil, '-1 minutes')");
        Assert.Equal(userId, accounts.SignIn("Vy", Password));
    }
}
