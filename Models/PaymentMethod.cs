namespace Nibble;

public static class PaymentMethod
{
    public const string PayPal = "PayPal";
    public const string NotSet = "Not set";

    public static readonly List<string> All = [PayPal, "Card", "Bank", "Other", NotSet];
}
