namespace Nibble;

/// <summary>
/// One payment on one day. A monthly subscription can have several in the list.
/// </summary>
public class Charge
{
    public required Subscription Subscription { get; init; }
    public required DateOnly Date { get; init; }
    public required ChargeWeek Week { get; init; }
    public string DateText { get; init; } = "";
    public bool IsSoon { get; init; }   // Inside the warning period.
    public bool IsRepeat { get; init; } // The same subscription is already higher up.
    public bool IsLastInWeek { get; set; }
    public string Note { get; init; } = "";
    public string YearText { get; init; } = ""; // Empty on repeats, so it never looks like paying twice.
    public double YearShare { get; init; }      // Compared with the most expensive one, from 0 to 1.
    public string Description { get; init; } = ""; // For tooltips and screen readers.
}

/// <summary>
/// A week in the list, and what leaves in it.
/// </summary>
public class ChargeWeek
{
    public string Label { get; init; } = "";
    public string TotalText { get; set; } = "";
}
