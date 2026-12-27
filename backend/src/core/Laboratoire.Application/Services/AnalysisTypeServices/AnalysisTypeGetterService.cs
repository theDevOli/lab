using Laboratoire.Application.DTO;
using Laboratoire.Application.Mapper;
using Laboratoire.Application.ServicesContracts;
using Laboratoire.Domain.RepositoryContracts;

namespace Laboratoire.Application.Services.AnalysisTypeServices;

public class AnalysisTypeGetterService
(
    ICatalogRepository catalogRepository,
    IParameterRepository parameterRepository
)
: IAnalysisTypeGetterService
{
    public async Task<IEnumerable<AnalysisTypeDtoGet>> GetAllAsync()
    {
        var catalogs = await catalogRepository.GetAllCatalogsAsync();
        var parameters = await parameterRepository.GetAllParametersAsync();

        return catalogs.Select(catalog => catalog.ToAnalysisTypeDto(parameters)).ToList();
    }
}
