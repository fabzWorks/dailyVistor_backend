namespace fyp2.Models;

public class UnpaidSummaryResult
{
    public int SubscriptionId { get; set; }
    public string BillingCycle { get; set; } = "MONTHLY";
    public string BillingPeriod { get; set; } = "";
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public int CurrentPeriodDays { get; set; }
    public decimal CurrentPeriodAmount { get; set; }
    public int UnpaidDays { get; set; }
    public decimal DailyRate { get; set; }
    public decimal UnpaidAmount { get; set; }
    public DateTime? LastPaymentDate { get; set; }
    public string PaymentRequestStatus { get; set; } = "NONE";
    public decimal PaymentRequestedAmount { get; set; }
    public DateTime? PaymentRequestedAt { get; set; }
}
