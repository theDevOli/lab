using System.ComponentModel.DataAnnotations;

namespace Laboratoire.Domain.Entity;

public class CashFlow
{
    [Required]
    public int? CashFlowId { get; set; }
    [Required]
    public int? TransactionId { get; set; }
    public string? Description { get; set; }
    public Guid? PartnerId { get; set; }
    public decimal? TotalPaid { get; set; }
    public DateTime? PaymentDate { get; set; }


    public override bool Equals(object? obj)
    {
        if (obj is null || obj.GetType() != this.GetType())
            return false;
        CashFlow other = (CashFlow)obj;
        return TransactionId == other.TransactionId &&
        TotalPaid == other.TotalPaid &&
        PaymentDate == other.PaymentDate;
    }

    public override int GetHashCode()
    => HashCode.Combine(CashFlowId, PaymentDate);

    public bool IsIncome()
    => TotalPaid > 0;

    public bool IsExpense()
    => TotalPaid < 0;

    public bool HasPayment()
    => TotalPaid is not null && TotalPaid != 0;

    /// <summary>
    /// Describes the entry by its amount when nobody wrote a description.
    /// </summary>
    public CashFlow DescribeWhenBlank()
    {
        if (string.IsNullOrEmpty(Description))
            Description = DescribeAmount();

        return this;
    }

    public static CashFlow ForProtocol(Protocol protocol, int? transactionId, decimal? totalPaid, DateTime? paymentDate)
    {
        var cashFlow = new CashFlow()
        {
            CashFlowId = protocol.CashFlowId,
            TransactionId = transactionId,
            PartnerId = protocol.PartnerId,
            TotalPaid = totalPaid,
            PaymentDate = paymentDate
        };
        var amount = cashFlow.DescribeAmount();
        cashFlow.Description = cashFlow.IsIncome() ? AppendProtocol(amount, protocol.ProtocolId) : amount;

        return cashFlow;
    }

    public static string AppendProtocol(string? description, string? protocolId)
    => $"{description}, protocolo: {protocolId}";

    private string DescribeAmount()
    => $"{(IsIncome() ? "Entrada" : "Saída")} de: R$ {TotalPaid?.ToString("F2")}";
}
