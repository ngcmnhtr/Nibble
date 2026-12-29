namespace Nibble;

/// <summary>
/// What the database holds for checking one user's sign-in.
/// </summary>
public class UserLogin
{
    public int UserId { get; set; }
    public byte[]? PasswordHash { get; set; }
    public byte[]? PasswordSalt { get; set; }
    public bool IsLocked { get; set; }
}
