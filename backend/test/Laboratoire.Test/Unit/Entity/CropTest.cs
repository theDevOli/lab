using Laboratoire.Domain.Entity;
using Laboratoire.Domain.ObjectValues;

namespace Laboratoire.Test.Unit.Entity;

public class CropTest
{
    private static readonly Fertilizer[] Fertilizers =
    [
        new() { Nitrogen = 20, Phosphorus = 20, Potassium = 20, Proportion = "1-1-1" },
        new() { Nitrogen = 10, Phosphorus = 30, Potassium = 10, Proportion = "1-3-1" },
    ];

    private static Crop CreateCrop() => new()
    {
        CropName = "Abacate",
        NitrogenFoundation = 80,
        NitrogenCover = 60,
        Phosphorus = new() { Min = 30, Med = 50, Max = 240 },
        Potassium = new() { Min = 40, Med = 60, Max = 80 },
        MinV = 60,
    };

    private static FertilizerSuggestion Suggest(double? phosphorus = null, double? potassium = null, double? v = null, double? ctc = null)
    => CreateCrop().SuggestFertilizer(new SoilAnalysis(phosphorus, potassium, v, ctc), Fertilizers);

    [Theory]
    [InlineData(null, 30)]
    [InlineData(10d, 30)]
    [InlineData(10.1, 50)]
    [InlineData(20d, 50)]
    [InlineData(20.1, 240)]
    public void SuggestFertilizer_ShouldChoosePhosphorusByResult(double? result, int expected)
    => Assert.Equal(expected, Suggest(phosphorus: result).PhosphorusNecessity);

    [Theory]
    [InlineData(null, 40)]
    [InlineData(30d, 40)]
    [InlineData(30.1, 60)]
    [InlineData(60d, 60)]
    [InlineData(60.1, 80)]
    public void SuggestFertilizer_ShouldChoosePotassiumByResult(double? result, int expected)
    => Assert.Equal(expected, Suggest(potassium: result).PotassiumNecessity);

    [Fact]
    public void SuggestFertilizer_ShouldCalculateLiming_WhenSoilIsBelowMinimum()
    {
        var suggestion = Suggest(v: 40, ctc: 10);

        Assert.Equal(2.5, suggestion.CalagemTon!.Value, 6);
        Assert.Equal(757.575758, suggestion.CalagemKg!.Value, 6);
    }

    [Theory]
    [InlineData(60d, 10d)]
    [InlineData(75d, 10d)]
    [InlineData(null, 10d)]
    [InlineData(40d, null)]
    public void SuggestFertilizer_ShouldNotLime_WhenNotNeededOrNotAnalyzed(double? v, double? ctc)
    {
        var suggestion = Suggest(v: v, ctc: ctc);

        Assert.Null(suggestion.CalagemTon);
        Assert.Null(suggestion.CalagemKg);
    }

    [Fact]
    public void SuggestFertilizer_ShouldCalculateBaseAndCover()
    {
        // 80-240-80 simplifies to 1-3-1.
        var suggestion = Suggest(phosphorus: 21, potassium: 61);

        Assert.Equal("10-30-10", suggestion.Base.Formulation);
        Assert.Equal(800, suggestion.Base.QuantityInHa);
        Assert.Equal(242.424242, suggestion.Base.QuantityInTarefa!.Value, 6);
        Assert.Equal("30-00-10", suggestion.Cover.Formulation);
        Assert.Equal(200, suggestion.Cover.QuantityInHa);
        Assert.Equal(60.606061, suggestion.Cover.QuantityInTarefa!.Value, 6);
    }

    [Fact]
    public void SuggestFertilizer_ShouldUseTheInformedValues_AndCalculateTheRest()
    {
        FertilizerSuggestion Suggest(NPKFormulation? @base, NPKFormulation? cover = null)
        => CreateCrop().SuggestFertilizer(
            new SoilAnalysis(5, 20, 50, 10), Fertilizers, new CropRecommendation { Base = @base, Cover = cover });
        var automatic = CreateCrop().SuggestFertilizer(new SoilAnalysis(5, 20, 50, 10), Fertilizers);

        var formulation = Suggest(new() { Formulation = "04-14-08" });
        Assert.Equal("04-14-08", formulation.Base.Formulation);
        Assert.Equal(automatic.NitrogenNecessity * 100.0 / 4, formulation.Base.QuantityInHa);
        Assert.Equal(automatic.Cover.ToText(), formulation.Cover.ToText());

        var perHectare = Suggest(new() { QuantityInHa = 330 }).Base;
        Assert.Equal(automatic.Base.Formulation, perHectare.Formulation);
        Assert.Equal(100, perHectare.QuantityInTarefa!.Value, 6);

        Assert.Equal(330, Suggest(null, new() { QuantityInTarefa = 100 }).Cover.QuantityInHa!.Value, 6);

        var both = Suggest(new() { Formulation = "00-20-20", QuantityInHa = 0, QuantityInTarefa = 7 }).Base;
        Assert.Equal("00-20-20, 0,00 kg/ha, 7,00 kg/tarefa", both.ToText());
    }

    [Theory]
    [InlineData("04-14-08", null, true)]
    [InlineData("4-14-8", null, true)]
    [InlineData(null, 0.0, true)]
    [InlineData("00-20-20", 100.0, true)]
    [InlineData("00-20-20", null, false)]
    [InlineData("4/14/8", null, false)]
    [InlineData(null, -1.0, false)]
    public void Recommendation_ShouldRefuseWhatCannotBeUsed(string? formulation, double? quantity, bool isValid)
    => Assert.Equal(isValid, new CropRecommendation
    {
        Cover = new() { Formulation = formulation!, QuantityInHa = quantity }
    }.FindProblem() is null);

    [Fact]
    public void SuggestFertilizers_ShouldReadTheSoilFromTheReport()
    {
        var report = new ReportPDF
        {
            Outputs =
            [
                new() { ParameterName = "Fósforo", Result = 21 },
                new() { ParameterName = "Potássio", Result = 61 },
                new() { ParameterName = "V-Índice de Saturação de Bases", Result = 40 },
                new() { ParameterName = "CTC", Result = 10 },
            ]
        };

        report.SuggestFertilizers([CreateCrop()], Fertilizers);

        var suggestion = Assert.Single(report.Suggestions!);
        Assert.Equal(240, suggestion.PhosphorusNecessity);
        Assert.Equal(80, suggestion.PotassiumNecessity);
        Assert.Equal(2.5, suggestion.CalagemTon!.Value, 6);
    }
}
