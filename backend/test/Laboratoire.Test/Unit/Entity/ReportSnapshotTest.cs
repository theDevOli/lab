using System.Text.Json;
using Laboratoire.Application.Mapper;
using Laboratoire.Domain.Entity;

namespace Laboratoire.Test.Unit.Entity;

public class ReportSnapshotTest
{
    private static readonly DateTime Today = new(2026, 12, 27);

    private static Parameter Iron(string unit, string vmp)
    => new() { ParameterId = 1, CatalogId = 9, ParameterName = "Ferro", InputQuantity = 1, Unit = unit, Vmp = vmp };

    private static ReportPDF Report(double iron = 5, int catalogId = 9)
    => new()
    {
        ClientName = "Maria",
        CatalogId = catalogId,
        LabelName = "Análise Foliar",
        ReportDate = Today,
        Results = [new ReportResult { ParameterId = 1, ValueA = iron }],
    };

    // Como volta do banco, depois de emitido.
    private static ReportSnapshot Issued(ReportPDF? report = null)
    {
        report ??= Report();
        report.FillOutputs([Iron("mg/kg", "10")]);
        var json = JsonSerializer.Serialize(report.ToSnapshot(), ReportMapper.SnapshotOptions);
        return JsonSerializer.Deserialize<ReportSnapshot>(json, ReportMapper.SnapshotOptions)!;
    }

    [Fact]
    public void IssuedReport_ShouldKeepItsType_WhenTheTypeChanges()
    {
        var later = Report();
        later.LabelName = "Outro nome";
        later.Snapshot = Issued();

        later.FillOutputs([Iron("g", "1"), new Parameter { ParameterId = 2, ParameterName = "Zinco" }]);

        var output = Assert.Single(later.Outputs!);
        Assert.Equal("mg/kg", output.Unit);
        Assert.False(output.IsParameterOutVmp());
        Assert.Equal("Análise Foliar", later.LabelName);
        Assert.Empty(later.FindChanges());
        Assert.False(later.CanIssue(Today));
    }

    [Fact]
    public void FindChanges_ShouldTellWhatChanged_AndHidePersonalDataInThePdf()
    {
        var later = Report(iron: 7);
        later.ClientName = "Maria Souza";
        later.ReportDate = Today.AddDays(-1);
        later.Snapshot = Issued();
        later.FillOutputs([Iron("g", "1")]);

        var changes = later.FindChanges();

        Assert.Equal(
            ["Cliente (cadastro corrigido)", "Data do laudo: de 27/12/2026 para 26/12/2026", "Ferro: de 5,00 para 7,00"],
            changes.Select(change => change.ToPublicText()));
        Assert.Equal("Maria", changes[0].Before);
    }

    [Fact]
    public void FindChanges_ShouldTellTheNewType_WhenTheProtocolChangesType()
    {
        var later = Report(catalogId: 8);
        later.LabelName = "Água";
        later.Snapshot = Issued();
        later.FillOutputs([Iron("g", "1")]);

        Assert.Equal("Tipo de laudo: de Análise Foliar para Água", Assert.Single(later.FindChanges()).ToPublicText());
        Assert.Equal("g", Assert.Single(later.Outputs!).Unit);
    }

    [Fact]
    public void FindChanges_ShouldKeepTheIssuedSuggestion_UntilResultsChange()
    {
        var issued = Report();
        issued.CropIds = [3];
        issued.Suggestions = [new FertilizerSuggestion { CropName = "Milho", CalagemTon = double.NaN }];
        foreach (var (iron, expected) in new[] { (5.0, "Milho"), (6.0, "Milho novo") })
        {
            var later = Report(iron);
            later.CropIds = [3];
            later.Suggestions = [new FertilizerSuggestion { CropName = "Milho novo" }];
            later.Snapshot = Issued(issued);
            later.FillOutputs([]);
            later.FindChanges();

            Assert.Equal(expected, later.Suggestions.Single().CropName);
        }
    }

    [Fact]
    public void FindChanges_ShouldTellTheInformedFertilizer()
    {
        static ReportPDF Create(string formulation, CropRecommendation[] informed)
        {
            var report = Report();
            report.ReportType = "Química";
            report.CropIds = [3];
            report.CropNames = ["Milho"];
            report.Recommendations = informed;
            report.Suggestions = [new FertilizerSuggestion
            {
                CropName = "Milho",
                Base = NPKFormulation.Create(formulation, 330),
                Cover = NPKFormulation.Create("30-00-10", 33)
            }];
            return report;
        }
        var later = Create("04-14-08", [new() { CropId = 3, Base = new() { Formulation = "04-14-08" } }]);
        later.Snapshot = Issued(Create("10-10-10", []));
        later.FillOutputs([]);

        Assert.Equal(
            "Milho, adubação de plantio: de 10-10-10, 330,00 kg/ha, 100,00 kg/tarefa para 04-14-08, 330,00 kg/ha, 100,00 kg/tarefa",
            Assert.Single(later.FindChanges()).ToPublicText());
    }

    [Fact]
    public void IssuedReport_ShouldKeepTheCalculatedValues_WhenAFormulaChanges()
    {
        var issued = Issued();
        Assert.True(issued.IsComplete());
        // Como se a conta de hoje desse outro valor.
        issued.Report.Outputs!.Single().Result = 1234;
        var later = Report();
        later.Snapshot = issued;
        later.FillOutputs([Iron("g", "1")]);

        Assert.Empty(later.FindChanges());
        Assert.Equal(1234, later.Outputs!.Single().Result);
        Assert.Equal(1234, issued.Print().Outputs!.Single().Result);
    }

    [Fact]
    public void CanIssue_ShouldWait_WhenThereIsNoResultOrTheDateIsInTheFuture()
    {
        var empty = Report();
        empty.Results = [];
        var future = Report();
        future.ReportDate = Today.AddDays(1);

        Assert.True(Report().CanIssue(Today));
        Assert.False(empty.CanIssue(Today));
        Assert.False(future.CanIssue(Today));
    }

    [Theory]
    [InlineData("0001/2027", false)]
    [InlineData("0001/2024", false)]
    [InlineData("0001/2023", true)]
    [InlineData(null, false)]
    public void EditPeriod_ShouldCloseAfterThreeYears(string? protocolId, bool isClosed)
    => Assert.Equal(isClosed, EditPeriod.IsClosed(protocolId, new DateTime(2027, 1, 1)));
}
