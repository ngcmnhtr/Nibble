namespace Nibble;

public static class Money
{
    // 1299 becomes $12.99.
    public static string Format(decimal cents) => $"${cents / 100m:N2}";
}
