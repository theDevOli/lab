namespace Laboratoire.Domain.Entity;

public class IssuedReportFilter
{
    public string[]? ProtocolIds { get; set; }
    public Guid? ReportId { get; set; }
    public Guid? ClientId { get; set; }
    public int? PropertyId { get; set; }
}
