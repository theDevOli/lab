using System.Globalization;

namespace Laboratoire.Domain.Entity;

/// <summary>
/// Payments and debts of the partners, by the date their protocols entered.
/// </summary>
public class PaymentReport
{
    private static readonly CultureInfo _culture = new("pt-BR");

    public int? Year { get; private init; }
    public string? PartnerName { get; set; }
    public DateTime Date { get; private init; }
    public decimal Paid { get; private init; }
    public decimal Pending { get; private init; }
    public int OldestDays { get; private init; }
    public int[] Years { get; set; } = [];
    // Todos os projetistas do ano, mesmo com um escolhido, para o filtro da tela.
    public PaymentTotal[] Partners { get; private init; } = [];
    // Os meses do ano escolhido ou, sem escolha, os anos.
    public PaymentTotal[] Periods { get; private init; } = [];
    public PaymentEntry[] Debts { get; private init; } = [];
    public PaymentEntry[] Payments { get; private init; } = [];

    public static PaymentReport Create(IEnumerable<PaymentEntry> entries, int? year, Guid? partnerId, DateTime today)
    {
        var all = entries.ToArray();
        var chosen = all.Where(entry => partnerId is null || entry.PartnerId == partnerId).ToArray();
        foreach (var entry in chosen)
            entry.CountDaysOpen(today);

        var debts = chosen
            .Where(entry => entry.Pending > 0)
            .OrderBy(entry => entry.EntryDate).ThenBy(entry => entry.ProtocolId)
            .ToArray();

        return new()
        {
            Year = year,
            Date = today,
            Paid = chosen.Sum(entry => entry.Paid),
            Pending = debts.Sum(entry => entry.Pending),
            OldestDays = debts.FirstOrDefault()?.DaysOpen ?? 0,
            Partners = all
                .GroupBy(entry => (entry.PartnerId, entry.PartnerName))
                .Select(group => PaymentTotal.Create(group.Key.PartnerName, group, group.Key.PartnerId))
                .OrderByDescending(total => total.Pending).ThenBy(total => total.Label)
                .ToArray(),
            Periods = year is null ? GetYears(chosen) : GetMonths(chosen),
            Debts = debts,
            Payments = chosen
                .Where(entry => entry.Paid > 0)
                .OrderBy(entry => entry.PaymentDate ?? entry.EntryDate).ThenBy(entry => entry.ProtocolId)
                .ToArray()
        };
    }

    private static PaymentTotal[] GetMonths(PaymentEntry[] entries)
    => Enumerable.Range(1, 12)
        .Select(month => PaymentTotal.Create(
            _culture.TextInfo.ToTitleCase(_culture.DateTimeFormat.GetAbbreviatedMonthName(month).TrimEnd('.')),
            entries.Where(entry => entry.EntryDate.Month == month)))
        .ToArray();

    private static PaymentTotal[] GetYears(PaymentEntry[] entries)
    => entries
        .GroupBy(entry => entry.EntryDate.Year)
        .OrderBy(group => group.Key)
        .Select(group => PaymentTotal.Create(group.Key.ToString(), group))
        .ToArray();
}

public record PaymentTotal(string? Label, decimal Paid, decimal Pending, Guid? PartnerId)
{
    public static PaymentTotal Create(string? label, IEnumerable<PaymentEntry> entries, Guid? partnerId = null)
    {
        var items = entries.ToArray();
        return new(label, items.Sum(entry => entry.Paid), items.Sum(entry => entry.Pending), partnerId);
    }
}
