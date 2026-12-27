using Laboratoire.Domain.Entity;

namespace Laboratoire.Application.ServicesContracts;

public interface IReportGetterPDFService
{
    Task<ReportPDF?> GetReportPDFAsync(Guid? reportId);
    /// <summary>Records what changed since the report was issued and returns it up to date.</summary>
    Task<ReportPDF?> RectifyAsync(Guid? reportId, Guid? userId);
}
