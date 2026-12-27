using Laboratoire.Domain.Entity;

namespace Laboratoire.Application.DTO;

public sealed class AnalysisTypeDtoGet
{
    public int? CatalogId { get; set; }
    public string? LabelName { get; set; }
    public string? ReportType { get; set; }
    public string? SampleType { get; set; }
    public decimal? Price { get; set; }
    public Legend[]? Legends { get; set; }
    public Parameter[]? Parameters { get; set; }
    // Arquivo que substitui o layout padrão deste tipo de laudo, quando existe.
    public string? LayoutFile { get; set; }
    public bool HasOwnLayout { get; set; }
}
