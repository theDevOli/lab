using Laboratoire.Application.DTO;
using Laboratoire.Application.Mapper;
using Laboratoire.Application.ServicesContracts;
using Laboratoire.Application.Utils;
using Laboratoire.Domain.Entity;
using Laboratoire.Domain.RepositoryContracts;
using Microsoft.Extensions.Logging;

namespace Laboratoire.Application.Services.AnalysisTypeServices;

public class AnalysisTypeSaverService
(
    IAnalysisTypeRepository analysisTypeRepository,
    ICatalogRepository catalogRepository,
    IParameterRepository parameterRepository,
    ILogger<AnalysisTypeSaverService> logger
)
: IAnalysisTypeSaverService
{
    public async Task<Error> AddAsync(AnalysisTypeDtoSave dto)
    {
        var analysisType = dto.ToAnalysisType();
        var error = Check(analysisType, await catalogRepository.GetAllCatalogsAsync());
        if (error.IsNotSuccess())
            return error;

        return ToResult(await analysisTypeRepository.AddAsync(analysisType), analysisType);
    }

    public async Task<Error> UpdateAsync(int catalogId, AnalysisTypeDtoSave dto)
    {
        var analysisType = dto.ToAnalysisType(catalogId);
        var catalogs = await catalogRepository.GetAllCatalogsAsync();
        if (catalogs.All(catalog => catalog.CatalogId != catalogId))
            return Error.SetError(ErrorMessage.NotFound, 404);

        var error = Check(analysisType, catalogs);
        if (error.IsNotSuccess())
            return error;

        var saved = (await parameterRepository.GetAllParametersAsync())
            .Where(parameter => parameter.CatalogId == catalogId)
            .ToArray();
        // Outra pessoa pode ter removido um ensaio com a janela aberta.
        if (analysisType.Parameters.Any(parameter => parameter.ParameterId is not null
            && saved.All(old => old.ParameterId != parameter.ParameterId)))
            return Error.SetError(ErrorMessage.AnalysisTypeChanged, 409);

        if (analysisType.Drops(saved) && await analysisTypeRepository.HasResultsAsync(catalogId))
            return Error.SetError(ErrorMessage.ParameterInUse, 409);

        return ToResult(await analysisTypeRepository.UpdateAsync(analysisType), analysisType);
    }

    private Error Check(AnalysisType analysisType, IEnumerable<Catalog> catalogs)
    {
        var problem = analysisType.FindProblem();
        if (problem is not null)
        {
            logger.LogWarning("Analysis type {LabelName} refused: {Problem}", analysisType.Catalog.LabelName, problem);
            return Error.SetError(problem, 400);
        }

        return catalogs.Any(analysisType.HasSameLabel)
            ? Error.SetError(ErrorMessage.AnalysisTypeExists, 409)
            : Error.SetSuccess();
    }

    private Error ToResult(bool ok, AnalysisType analysisType)
    {
        if (ok)
            return Error.SetSuccess();

        logger.LogError("Failed to save analysis type {LabelName}", analysisType.Catalog.LabelName);
        return Error.SetError(ErrorMessage.DbError, 500);
    }
}
