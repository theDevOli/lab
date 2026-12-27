using Laboratoire.Application.DTO;
using Laboratoire.Application.Services.AnalysisTypeServices;
using Laboratoire.Domain.Entity;
using Laboratoire.Domain.RepositoryContracts;
using Microsoft.Extensions.Logging;
using Moq;

namespace Laboratoire.Test.Unit.Services.AnalysisTypeServices;

public class AnalysisTypeSaverServiceTest
{
    private readonly Mock<IAnalysisTypeRepository> _repositoryMock = new();
    private readonly AnalysisTypeSaverService _service;

    public AnalysisTypeSaverServiceTest()
    {
        var catalogMock = new Mock<ICatalogRepository>();
        catalogMock.Setup(repository => repository.GetAllCatalogsAsync())
            .ReturnsAsync([
                new Catalog { CatalogId = 1, LabelName = "Análise Foliar" },
                new Catalog { CatalogId = 2, LabelName = "Análise Química" }]);
        var parameterMock = new Mock<IParameterRepository>();
        parameterMock.Setup(repository => repository.GetAllParametersAsync())
            .ReturnsAsync([
                new Parameter { ParameterId = 10, CatalogId = 1, ParameterName = "Ferro" },
                new Parameter { ParameterId = 11, CatalogId = 1, ParameterName = "Zinco" },
                new Parameter { ParameterId = 20, CatalogId = 2, ParameterName = "pH" }]);
        _repositoryMock.Setup(repository => repository.AddAsync(It.IsAny<AnalysisType>())).ReturnsAsync(true);
        _repositoryMock.Setup(repository => repository.UpdateAsync(It.IsAny<AnalysisType>())).ReturnsAsync(true);

        _service = new(_repositoryMock.Object, catalogMock.Object, parameterMock.Object,
            Mock.Of<ILogger<AnalysisTypeSaverService>>());
    }

    private static AnalysisTypeDtoSave Dto(string labelName, params int?[] parameterIds)
    => new()
    {
        LabelName = labelName,
        ReportType = "Foliar",
        SampleType = "Folha",
        Price = 10,
        Legends = [],
        Parameters = parameterIds.Select((id, index) => new AnalysisParameterDto
        {
            ParameterId = id,
            ParameterName = $"Ensaio {index}",
            InputQuantity = 1,
            Unit = " "
        }).ToArray()
    };

    [Fact]
    public async Task AddAsync_ShouldSaveTypeWithNewParameters()
    {
        var error = await _service.AddAsync(Dto(" Análise de Adubo ", 10, null));

        Assert.False(error.IsNotSuccess());
        _repositoryMock.Verify(repository => repository.AddAsync(It.Is<AnalysisType>(type =>
            type.Catalog.LabelName == "Análise de Adubo"
            && type.Parameters.All(parameter => parameter.ParameterId == null && parameter.Unit == null))));
    }

    [Fact]
    public async Task AddAsync_ShouldRefuseRepeatedNameAndProblem()
    {
        Assert.Equal(409, (await _service.AddAsync(Dto("análise foliar", 1))).StatusCode);
        Assert.Equal(400, (await _service.AddAsync(Dto("Outra"))).StatusCode);
        _repositoryMock.Verify(repository => repository.AddAsync(It.IsAny<AnalysisType>()), Times.Never);
    }

    [Theory]
    [InlineData(1, "Análise Foliar", 200, 10, 11, null)]
    [InlineData(1, "Análise Química", 409, 10, 11)]
    [InlineData(1, "Análise Foliar", 409, 10, 11, 20)]
    [InlineData(9, "Análise Foliar 2", 404, 10, 11)]
    public async Task UpdateAsync_ShouldCheckNameAndParameters(int catalogId, string labelName, int status, params object?[] ids)
    {
        var error = await _service.UpdateAsync(catalogId, Dto(labelName, ids.Select(id => (int?)id).ToArray()));

        Assert.Equal(status == 200, !error.IsNotSuccess());
        if (status != 200)
            Assert.Equal(status, error.StatusCode);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UpdateAsync_ShouldRemoveParameterOnlyWithoutResults(bool hasResults)
    {
        _repositoryMock.Setup(repository => repository.HasResultsAsync(1)).ReturnsAsync(hasResults);

        var error = await _service.UpdateAsync(1, Dto("Análise Foliar", 10));

        Assert.Equal(hasResults, error.IsNotSuccess());
        _repositoryMock.Verify(repository => repository.UpdateAsync(It.IsAny<AnalysisType>()), hasResults ? Times.Never : Times.Once);
    }
}
