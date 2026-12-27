using Laboratoire.Domain.Entity;

namespace Laboratoire.Domain.RepositoryContracts;

public interface IReportRepository
{
    Task<IEnumerable<Report>> GetAllReportsAsync();
    Task<Report?> GetReportByIdAsync(Guid? reportId);
    Task<ReportPDF?> GetReportPDFAsync(Guid? reportId);
    Task<bool> DoesReportExistsAsync(Report report);
    Task<Guid?> AddReportAsync(Report report);
    Task<bool> DeleteReportAsync(Guid? reportId);
    Task<bool> PatchReportAsync(Report report);
    /// <summary>
    /// Saves the report of each protocol. <paramref name="created"/> has the reports that do not exist yet.
    /// </summary>
    Task<bool> SaveBatchAsync(IReadOnlyDictionary<string, Report> reports, ISet<Guid?> created);
    Task<bool> ResetReportAsync(Guid? reportId);
}
