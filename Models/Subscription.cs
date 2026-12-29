using System;
using System.Collections.Generic;
using System.Text;

namespace Nibble;

public class Subscription
{
    public int SubscriptionId { get; set; }
    public int UserId { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = "";
    public string Name { get; set; } = "";
    public int PriceCents { get; set; }
    public string Currency { get; set; } = Nibble.Currency.Default;
    public string PriceText => Money.Format(PriceCents, Currency);
    public string? PaidWith { get; set; } // Empty until someone picks one.
    public string PaidWithText => PaidWith ?? PaymentMethod.NotSet;
    public int CycleMonths { get; set; }
    public string CycleText => CycleMonths == 12 ? "Yearly" : "Monthly";
    public long YearlyCents => PriceCents * 12L / CycleMonths;
    public decimal MonthlyCents => PriceCents / (decimal)CycleMonths;
    public DateOnly FirstChargeDate { get; set; }
    public int WarnDays { get; set; }
    public DateOnly? CancelledOn { get; set; }

    // The first charge that falls on or after today.
    public DateOnly GetNextCharge(DateOnly today)
    {
        if (FirstChargeDate >= today) return FirstChargeDate;

        var monthsSinceFirst = (today.Year - FirstChargeDate.Year) * 12 + today.Month - FirstChargeDate.Month;
        var cycles = monthsSinceFirst / CycleMonths;

        // Always count from the first date, so January 31 gives February 28, then March 31.
        var charge = FirstChargeDate.AddMonths(cycles * CycleMonths);
        return charge >= today ? charge : FirstChargeDate.AddMonths((cycles + 1) * CycleMonths);
    }

    // Every charge from one day to another, both included.
    public IEnumerable<DateOnly> GetCharges(DateOnly from, DateOnly to)
    {
        for (var date = GetNextCharge(from); date <= to; date = GetNextCharge(date.AddDays(1)))
            yield return date;
    }

    // The warning to show, or null if the next charge is further away than WarnDays.
    public string? GetWarning(DateOnly today)
    {
        var nextCharge = GetNextCharge(today);
        var daysLeft = nextCharge.DayNumber - today.DayNumber;
        if (daysLeft > WarnDays) return null;

        var when = daysLeft switch
        {
            0 => "today",
            1 => "tomorrow",
            _ => $"in {daysLeft} days"
        };

        // A first charge still ahead can be a free trial about to end.
        var what = nextCharge == FirstChargeDate ? "first charge" : "next charge";
        return $"{Name}: {what} {when}, {nextCharge:MMM d}, {PriceText}";
    }
}
