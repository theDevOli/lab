using Laboratoire.Domain.Entity;

namespace Laboratoire.Test.Unit.Entity;

public class PaymentReportTest
{
    private static readonly Guid _ana = Guid.NewGuid();
    private static readonly Guid _bia = Guid.NewGuid();
    private static readonly DateTime _today = new(2026, 12, 27);

    private static PaymentEntry Entry(string id, Guid partner, DateTime entry, decimal price, decimal paid)
    => new()
    {
        ProtocolId = id,
        PartnerId = partner,
        PartnerName = partner == _ana ? "Ana" : "Bia",
        EntryDate = entry,
        PaymentDate = paid > 0 ? entry : null,
        Price = price,
        Paid = paid
    };

    private static PaymentEntry[] Entries()
    =>
    [
        Entry("0003/2026", _ana, new(2026, 12, 17), 60, 0),
        Entry("0001/2026", _ana, new(2026, 3, 1), 100, 40),
        Entry("0002/2026", _bia, new(2026, 3, 5), 80, 90)
    ];

    [Fact]
    public void Create_ShouldAddUpPaymentsAndDebts()
    {
        var report = PaymentReport.Create(Entries(), 2026, null, _today);

        Assert.Equal(130, report.Paid);
        // Quem pagou a mais não abate a dívida dos outros.
        Assert.Equal(120, report.Pending);
        Assert.Equal(["0001/2026", "0003/2026"], report.Debts.Select(entry => entry.ProtocolId));
        Assert.Equal(301, report.OldestDays);
        Assert.Equal(["Ana", "Bia"], report.Partners.Select(total => total.Label));
        Assert.Equal(12, report.Periods.Length);
        Assert.Equal(new PaymentTotal("Mar", 130, 60, null), report.Periods[2]);
    }

    [Fact]
    public void Create_ShouldKeepAllPartnersForTheFilter_WhenOneIsChosen()
    {
        var report = PaymentReport.Create(Entries(), 2026, _bia, _today);

        Assert.Equal(2, report.Partners.Length);
        Assert.Equal(90, report.Paid);
        Assert.Empty(report.Debts);
        Assert.Equal(0, report.OldestDays);
        Assert.Equal("0002/2026", Assert.Single(report.Payments).ProtocolId);
    }

    [Fact]
    public void Create_ShouldGroupByYear_WhenNoYearIsChosen()
    {
        var report = PaymentReport.Create(
            [.. Entries(), Entry("0001/2025", _ana, new(2025, 5, 2), 50, 0)], null, null, _today);

        Assert.Equal(["2025", "2026"], report.Periods.Select(total => total.Label));
        Assert.Equal(50, report.Periods[0].Pending);
    }
}
