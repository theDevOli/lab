namespace Laboratoire.Domain.Entity;

/// <summary>
/// What a partner owes and has paid for one protocol.
/// </summary>
public class PaymentEntry
{
    public string? ProtocolId { get; set; }
    public Guid? PartnerId { get; set; }
    public string? PartnerName { get; set; }
    public string? ClientName { get; set; }
    public DateTime EntryDate { get; set; }
    public DateTime? PaymentDate { get; set; }
    public decimal Price { get; set; }
    public decimal Paid { get; set; }
    public decimal Pending => Math.Max(Price - Paid, 0);
    public int DaysOpen { get; private set; }

    public void CountDaysOpen(DateTime today)
    => DaysOpen = Pending > 0 ? Math.Max((today.Date - EntryDate.Date).Days, 0) : 0;
}
