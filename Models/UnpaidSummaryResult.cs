namespace fyp2.Models;

public class UnpaidSummaryResult
{
    public int SubscriptionId { get; set; }
    public int UnpaidDays { get; set; }
    public decimal DailyRate { get; set; }
    public decimal UnpaidAmount { get; set; }
    public DateTime? LastPaymentDate { get; set; }
    public string PaymentRequestStatus { get; set; } = "NONE";
    public decimal PaymentRequestedAmount { get; set; }
    public DateTime? PaymentRequestedAt { get; set; }
}
