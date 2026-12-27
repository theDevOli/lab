using Laboratoire.Application.DTO;

namespace Laboratoire.Application.ServicesContracts;

public interface IAnalysisTypeGetterService
{
    Task<IEnumerable<AnalysisTypeDtoGet>> GetAllAsync();
}
