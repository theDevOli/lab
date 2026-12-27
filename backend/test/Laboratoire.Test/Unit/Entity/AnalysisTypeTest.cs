using Laboratoire.Domain.Entity;
using Laboratoire.Domain.ObjectValues;

namespace Laboratoire.Test.Unit.Entity;

public class AnalysisTypeTest
{
    private static Parameter Typed(string name, int quantity = 1, string? equation = null, string? vmp = null, string? unit = "mg/L")
    => new() { ParameterName = name, InputQuantity = quantity, Equation = equation, Vmp = vmp, Unit = unit };

    private static AnalysisType TypeWith(params Parameter[] parameters)
    => new() { Catalog = new Catalog { CatalogId = 1, LabelName = "Análise Foliar", Legends = [] }, Parameters = parameters };

    [Theory]
    [InlineData(1, null)]
    [InlineData(1, "x*1.65")]
    [InlineData(2, "(i-f)*300")]
    [InlineData(3, "(f-i)*1000000/v")]
    public void FindProblem_ShouldAcceptTypedParameter(int quantity, string? equation)
    => Assert.Null(TypeWith(Typed("Ferro", quantity, equation)).FindProblem());

    [Theory]
    [InlineData(1, "x*1,65")]
    [InlineData(1, "x*")]
    [InlineData(1, "y*2")]
    [InlineData(1, "f-i")]
    [InlineData(2, "x/v")]
    [InlineData(3, null)]
    [InlineData(4, null)]
    [InlineData(0, null)]
    public void FindProblem_ShouldRefuseParameterThatCannotBeCalculated(int quantity, string? equation)
    => Assert.StartsWith("Ferro", TypeWith(Typed("Ferro", quantity, equation)).FindProblem());

    [Fact]
    public void FindProblem_ShouldAskForTheSourcesOfACalculatedParameter()
    {
        var silte = Typed("Silte", 0);

        Assert.Contains("Areia, Argila", TypeWith(silte).FindProblem());
        Assert.Null(TypeWith(silte, Typed("areia"), Typed("Argila")).FindProblem());
    }

    [Fact]
    public void FindProblem_ShouldRefuseEmptyRepeatedAndUnsafeText()
    {
        Assert.NotNull(TypeWith().FindProblem());
        Assert.Contains("repetido", TypeWith(Typed("pH"), Typed(" PH ")).FindProblem());
        Assert.NotNull(TypeWith(Typed("Ferro", unit: "<script>")).FindProblem());
        Assert.Null(TypeWith(Typed("Ferro", unit: "cmol<sub>c</sub>/kg")).FindProblem());
        Assert.NotNull(TypeWith(Typed("Ferro", vmp: "até dez")).FindProblem());
    }

    [Theory]
    [InlineData("0.2", 0.2, true)]
    [InlineData("0,2", 0.3, false)]
    [InlineData("0", 1, false)]
    [InlineData("> 60", 59, false)]
    [InlineData("< 5", 5, true)]
    [InlineData("5-9", 7, true)]
    [InlineData("5-9", 9.1, false)]
    [InlineData("> 5 e < 9", 4, false)]
    public void PermittedLimit_ShouldCompareWithTheResult(string text, double result, bool allowed)
    => Assert.Equal(allowed, PermittedLimit.Parse(text)!.Allows(result));

    [Fact]
    public void Parse_ShouldNotFail_WhenSourcesHaveNoResult()
    {
        var outputs = TableOutput.Parse([], [Typed("RAS", 0), Typed("Água Disponível (AD)", 0), Typed("Ferro", vmp: "> 1")]).ToArray();

        var iron = outputs.Single(output => output.ParameterName == "Ferro");
        Assert.Equal("ND", iron.GetResult());
        Assert.False(iron.IsParameterOutVmp());
        Assert.Equal("ND", outputs.Single(output => output.ParameterName == "RAS").GetResult());
    }

    private static ReportPDF Report(params TableOutput[] outputs)
    => new() { Outputs = outputs, Results = [new ReportResult()] };

    [Theory]
    [InlineData("0.2", "0,2")]
    [InlineData("> 0.2", "> 0,2")]
    [InlineData("5-9", "5 a 9")]
    [InlineData(null, "-")]
    public void GetVmp_ShouldPrintTheLimitInPortuguese(string? vmp, string expected)
    => Assert.Equal(expected, new TableOutput { Vmp = vmp, Unit = "mg/L" }.GetVmp());

    [Theory]
    [InlineData("C1", "S4", "baixa probabilidade de causar problemas de salinização", "não é indicada para irrigação")]
    [InlineData("C4", "S1", "não é recomendada para uso em condições normais", "baixo risco")]
    public void GetIrrigationConclusion_ShouldReadCAsSalinityAndSAsSodium(string salinity, string sodium, string first, string second)
    {
        var text = new ReportPDF
        {
            Outputs = [new() { ParameterName = "Salinidade", ResultStr = salinity }, new() { ParameterName = "Sodicidade", ResultStr = sodium }]
        }.GetIrrigationConclusion()!;

        Assert.InRange(text.IndexOf(first), 0, text.IndexOf(second));
        Assert.Contains(". ", text);
        Assert.Null(new ReportPDF { Outputs = [] }.GetIrrigationConclusion());
    }

    [Theory]
    [InlineData(9.9, true)]
    [InlineData(10.0, false)]
    [InlineData(null, false)]
    public void GetDeionizedNote_ShouldNeedALowConductivity(double? conductivity, bool isExpected)
    {
        var report = new ReportPDF { Outputs = [new() { ParameterName = "Condutividade Elétrica", Result = conductivity }] };

        Assert.Equal(isExpected, report.GetDeionizedNote() is not null);
    }

    [Fact]
    public void GetConclusion_ShouldNameWhatIsOutOfTheLimit()
    {
        var ok = new TableOutput { ParameterName = "Ferro", Result = 1, Vmp = "2", OfficialDoc = "Portaria 888" };
        var bad = new TableOutput { ParameterName = "pH", Result = 10, Vmp = "5-9", OfficialDoc = "Portaria 888" };

        Assert.Equal("Os valores apresentados estão de acordo com os limites permitidos (Portaria 888).", Report(ok).GetConclusion());
        Assert.Contains("exceção para o parâmetro (pH)", Report(ok, bad).GetConclusion());
        Assert.StartsWith("Todos os valores apresentados (pH) não estão", Report(bad).GetConclusion());
        Assert.Null(Report(new TableOutput { ParameterName = "Cor", Result = 1 }).GetConclusion());
    }

    [Theory]
    [InlineData("Análise Físico-Química", "analise_fisico-quimica")]
    [InlineData("Análise de Potabilidade e Irrigação", "analise_potabilidade_irrigacao")]
    [InlineData("Efluente Bruto", "efluente")]
    [InlineData("../../Análise", "analise")]
    [InlineData(null, "")]
    public void GetLayoutName_ShouldBeASafeFileName(string? labelName, string expected)
    => Assert.Equal(expected, Catalog.GetLayoutName(labelName));
}
