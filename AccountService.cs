namespace Nibble;

/// <summary>
/// Creates accounts and checks sign-ins. The SQL is in SubscriptionStore.
/// </summary>
public class AccountService
{
    public const int MinPasswordLength = 8;

    private readonly SubscriptionStore store = new();

    // Returns the new user's ID, or null if the username is taken.
    public int? CreateAccount(string username, string password)
    {
        var salt = PasswordHasher.NewSalt();
        return store.AddUser(username, PasswordHasher.Hash(password, salt), salt);
    }

    // Returns the user's ID, or null for a wrong name, a wrong password or a locked account.
    public int? SignIn(string username, string password)
    {
        var login = store.GetLogin(username);

        if (login?.PasswordHash is null || login.PasswordSalt is null)
        {
            // Hash anyway, so a fast answer doesn't show that the username doesn't exist.
            PasswordHasher.Hash(password, PasswordHasher.NewSalt());
            return null;
        }

        var matches = PasswordHasher.Matches(password, login.PasswordSalt, login.PasswordHash);
        if (login.IsLocked) return null;

        if (!matches)
        {
            store.RecordFailedLogin(login.UserId);
            return null;
        }

        store.ResetFailedLogins(login.UserId);
        return login.UserId;
    }
}
