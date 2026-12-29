using System;
using System.Collections.Generic;
using System.Text;

namespace Nibble;

public class Subscription
{
    public int SubscriptionId { get; set; }
    public int UserId { get; set; }
    public int CategoryId { get; set; }
    public string Name { get; set; } = "";
    public int PriceCents { get; set; }
    public int CycleMonths { get; set; }
    public DateOnly FirstChargeDate { get; set; }
    public int WarnDays { get; set; }
    public DateOnly? CancelledOn { get; set; }
}
