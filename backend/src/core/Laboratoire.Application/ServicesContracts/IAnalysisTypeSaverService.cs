using Laboratoire.Application.DTO;
using Laboratoire.Application.Utils;

namespace Laboratoire.Application.ServicesContracts;

public interface IAnalysisTypeSaverService
{
    Task<Error> AddAsync(AnalysisTypeDtoSave dto);
    Task<Error> UpdateAsync(int catalogId, AnalysisTypeDtoSave dto);
}
