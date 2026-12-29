using System.Globalization;
using System.Windows;

namespace Nibble;

/// <summary>
/// The form for adding a subscription, or editing one that is passed in.
/// </summary>
public partial class SubscriptionWindow : Window
{
    private readonly int subscriptionId;

    // One key per form, so saving the same form twice adds one row.
    public Guid RequestKey { get; } = Guid.NewGuid();

    // What was typed. Only read this after ShowDialog returns true.
    public Subscription Subscription { get; private set; } = new();

    public SubscriptionWindow(List<Category> categories, Subscription? existing = null)
    {
        InitializeComponent();
        CategoryBox.ItemsSource = categories;
        NameBox.Focus();

        if (existing is null) return;

        Title = "Edit subscription";
        subscriptionId = existing.SubscriptionId;
        NameBox.Text = existing.Name;
        PriceBox.Text = (existing.PriceCents / 100m).ToString("0.00");
        CategoryBox.SelectedValue = existing.CategoryId;
        CycleBox.SelectedIndex = existing.CycleMonths == 12 ? 1 : 0;
        FirstChargePicker.SelectedDate = existing.FirstChargeDate.ToDateTime(TimeOnly.MinValue);
        WarnDaysBox.Text = existing.WarnDays.ToString();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (name == "")
        {
            ErrorText.Text = "Enter a name.";
            return;
        }

        if (!TryReadCents(PriceBox.Text, out var priceCents))
        {
            ErrorText.Text = "Enter the price as a number, like 12.99.";
            return;
        }

        if (CategoryBox.SelectedItem is not Category category)
        {
            ErrorText.Text = "Pick a category.";
            return;
        }

        if (FirstChargePicker.SelectedDate is not DateTime firstCharge)
        {
            ErrorText.Text = "Pick the first charge date.";
            return;
        }

        if (!int.TryParse(WarnDaysBox.Text, out var warnDays) || warnDays < 0 || warnDays > 365)
        {
            ErrorText.Text = "Enter the warning days as a whole number from 0 to 365.";
            return;
        }

        Subscription = new Subscription
        {
            SubscriptionId = subscriptionId,
            CategoryId = category.CategoryId,
            CategoryName = category.Name,
            Name = name,
            PriceCents = priceCents,
            CycleMonths = CycleBox.SelectedIndex == 1 ? 12 : 1,
            FirstChargeDate = DateOnly.FromDateTime(firstCharge),
            WarnDays = warnDays
        };
        DialogResult = true;
    }

    // Commas between thousands are refused, so "12,99" can't be read as 1299 dollars.
    private static bool TryReadCents(string text, out int cents)
    {
        cents = 0;
        var style = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;
        if (!decimal.TryParse(text, style, CultureInfo.CurrentCulture, out var price)) return false;
        if (price > 1_000_000 || price * 100 % 1 != 0) return false;

        cents = (int)(price * 100);
        return true;
    }
}
