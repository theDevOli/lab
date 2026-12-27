using Laboratoire.Domain.Entity;

namespace Laboratoire.Domain.RepositoryContracts;

public interface IAnalysisTypeRepository
{
    Task<bool> AddAsync(AnalysisType analysisType);
    Task<bool> UpdateAsync(AnalysisType analysisType);
    Task<bool> HasResultsAsync(int? catalogId);
}
