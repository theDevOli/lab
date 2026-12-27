using System.Globalization;
using Laboratoire.Application.DTO;
using Laboratoire.Application.Mapper;
using Laboratoire.Domain.Entity;

namespace Laboratoire.Test.Unit.Entity;

public class CashFlowTest
{
    public CashFlowTest() => CultureInfo.CurrentCulture = new CultureInfo("pt-BR");

    [Theory]
    [InlineData(null, 70, "Entrada de: R$ 70,00")]
    [InlineData("  ", -50, "Saída de: R$ -50,00")]
    [InlineData(" Compra de reagente ", -50, "Compra de reagente")]
    public void ToCashFlow_ShouldDescribeTheAmount_OnlyWhenDescriptionIsBlank(string? description, int amount, string expected)
    {
        var dto = new CashFlowDtoUpsert { Description = description, TotalPaid = amount };

        Assert.Equal(expected, dto.ToCashFlow().Description);
        Assert.Equal(expected, dto.ToCashFlow(1).Description);
    }

    [Fact]
    public void CreateCashFlow_ShouldNameTheProtocol_WhenItIsAnIncome()
    {
        var protocol = new Protocol { ProtocolId = "0001/2026", CashFlowId = 7, PartnerId = Guid.NewGuid() };
        var paymentDate = new DateTime(2026, 12, 27);

        var cashFlow = protocol.CreateCashFlow(2, 1234.5m, paymentDate);

        Assert.Equal("Entrada de: R$ 1234,50, protocolo: 0001/2026", cashFlow.Description);
        Assert.Equal(7, cashFlow.CashFlowId);
        Assert.Equal(2, cashFlow.TransactionId);
        Assert.Equal(protocol.PartnerId, cashFlow.PartnerId);
        Assert.Equal(1234.5m, cashFlow.TotalPaid);
        Assert.Equal(paymentDate, cashFlow.PaymentDate);
    }

    [Fact]
    public void CreateCashFlow_ShouldNotNameTheProtocol_WhenItIsAnExpense()
    => Assert.Equal("Saída de: R$ -50,00", new Protocol { ProtocolId = "0001/2026" }.CreateCashFlow(2, -50, null).Description);

    [Fact]
    public void AppendProtocol_ShouldKeepTheDescription()
    => Assert.Equal("Pix, protocolo: 0001/2026", CashFlow.AppendProtocol("Pix", "0001/2026"));

    [Theory]
    [InlineData(null, false, false, false)]
    [InlineData(0, false, false, false)]
    [InlineData(10, true, true, false)]
    [InlineData(-10, true, false, true)]
    public void Amount_ShouldDefineTheKindOfEntry(int? amount, bool hasPayment, bool isIncome, bool isExpense)
    {
        var cashFlow = new CashFlow { TotalPaid = amount };

        Assert.Equal(hasPayment, cashFlow.HasPayment());
        Assert.Equal(isIncome, cashFlow.IsIncome());
        Assert.Equal(isExpense, cashFlow.IsExpense());
    }
}
