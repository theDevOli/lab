using Laboratoire.Application.Services.ReportServices;
using Laboratoire.Domain.Entity;
using Laboratoire.Domain.RepositoryContracts;
using Microsoft.Extensions.Logging;
using Moq;

namespace Laboratoire.Test.Unit.Services.ReportServices;

public class ReportBatchServiceTest
{
    private readonly Mock<IReportRepository> _reportMock = new();
    private readonly ReportBatchService _service;
    private readonly Guid _reportId = Guid.NewGuid();

    public ReportBatchServiceTest()
    {
        var protocolMock = new Mock<IProtocolRepository>();
        protocolMock.Setup(repository => repository.GetAllProtocolsAsync()).ReturnsAsync([
            new Protocol { ProtocolId = "0001/2026", CatalogId = 1, ReportId = _reportId },
            new Protocol { ProtocolId = "0002/2026", CatalogId = 1 },
            new Protocol { ProtocolId = "0003/2026", CatalogId = 1 },
            new Protocol { ProtocolId = "0003/2026", CatalogId = 1 }]);
        var parameterMock = new Mock<IParameterRepository>();
        parameterMock.Setup(repository => repository.GetAllParametersAsync()).ReturnsAsync([
            new Parameter { ParameterId = 10, CatalogId = 1, ParameterName = "Ferro", InputQuantity = 1, Equation = "x*2" },
            new Parameter { ParameterId = 11, CatalogId = 1, ParameterName = "Areia", InputQuantity = 2 },
            new Parameter { ParameterId = 12, CatalogId = 1, ParameterName = "Silte", InputQuantity = 0 },
            new Parameter { ParameterId = 20, CatalogId = 2, ParameterName = "pH", InputQuantity = 1 }]);
        _reportMock.Setup(repository => repository.SaveBatchAsync(It.IsAny<IReadOnlyDictionary<string, Report>>(), It.IsAny<ISet<Guid?>>()))
            .ReturnsAsync(true);
        _service = new(protocolMock.Object, parameterMock.Object, _reportMock.Object, Mock.Of<ILogger<ReportBatchService>>());
    }

    private static ProtocolResults Item(string protocolId, params ReportResult[] results)
    => new() { ProtocolId = protocolId, Results = results };
    private static ReportResult Iron(double? value = 3) => new() { ParameterId = 10, ValueA = value, Equation = "x*999" };
    private static ReportResult Sand(double? final = 5) => new() { ParameterId = 11, ValueA = 1, ValueB = final };

    [Fact]
    public async Task SaveResultsAsync_ShouldSaveAllWithTheEquationOfTheType()
    {
        var error = await _service.SaveResultsAsync([Item("0001/2026", Iron(), Sand()), Item("0002/2026", Iron(0), Sand())]);

        Assert.False(error.IsNotSuccess());
        _reportMock.Verify(repository => repository.SaveBatchAsync(
            It.Is<IReadOnlyDictionary<string, Report>>(reports => reports.Count == 2
                && reports["0001/2026"].ReportId == _reportId
                && reports["0001/2026"].Results![0].Equation == "x*2"),
            It.Is<ISet<Guid?>>(created => created.Count == 1 && !created.Contains(_reportId))), Times.Once);
    }

    public static TheoryData<ProtocolResults[], string> Refused => new()
    {
        { [], "Nenhum" },
        { [Item("0009/2026", Iron(), Sand())], "não encontrado" },
        { [Item("0003/2026", Iron(), Sand())], "mais de um" },
        { [Item("0002/2026", Iron(), Sand()), Item("0002/2026", Iron(), Sand())], "repetido" },
        { [Item("0001/2026", Iron(), Sand()), Item("0002/2026", Iron())], "falta o resultado de Areia" },
        { [Item("0002/2026", Iron(), Sand(null))], "falta o resultado de Areia" },
        { [Item("0002/2026", Iron(-1), Sand())], "negativo" },
        { [Item("0002/2026", Iron(), Sand(), new ReportResult { ParameterId = 20, ValueA = 7 })], "não é deste tipo" },
    };

    [Theory]
    [MemberData(nameof(Refused))]
    public async Task SaveResultsAsync_ShouldSaveNothing_WhenOneIsWrong(ProtocolResults[] batch, string message)
    {
        var error = await _service.SaveResultsAsync(batch);

        Assert.Equal(400, error.StatusCode);
        Assert.Contains(message, error.Message);
        _reportMock.Verify(repository => repository.SaveBatchAsync(It.IsAny<IReadOnlyDictionary<string, Report>>(), It.IsAny<ISet<Guid?>>()), Times.Never);
    }
}
