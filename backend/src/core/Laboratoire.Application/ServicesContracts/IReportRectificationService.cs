using Laboratoire.Application.DTO;
using Laboratoire.Application.Utils;
using Laboratoire.Domain.Entity;

namespace Laboratoire.Application.ServicesContracts;

public interface IReportRectificationService
{
    /// <summary>Refuses a change to the report of an old protocol. Its payment is still accepted.</summary>
    Task<Error> CheckPeriodAsync(ProtocolDtoUpdate protocol);
    Task<Error> CheckPeriodAsync(Guid? reportId);
    Error CheckPeriod(IEnumerable<string?> protocolIds);

    /// <summary>Records what changed in the issued reports that the filter finds.</summary>
    Task RecordAsync(IssuedReportFilter filter, Guid? userId);
    Task<IEnumerable<Rectification>> GetRectificationsAsync(Guid reportId);
}
