using Laboratoire.Application.Utils;
using Laboratoire.Domain.Entity;

namespace Laboratoire.Application.ServicesContracts;

public interface IReportBatchService
{
    Task<Error> SaveResultsAsync(ProtocolResults[] batch);
}
