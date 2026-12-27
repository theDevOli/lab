using Laboratoire.Application.DTO;
using Laboratoire.Domain.Entity;

namespace Laboratoire.Application.Mapper;

public static class AnalysisTypeMapper
{
    public static AnalysisType ToAnalysisType(this AnalysisTypeDtoSave dto, int? catalogId = null)
    => new()
    {
        Catalog = new Catalog()
        {
            CatalogId = catalogId,
            ReportType = dto.ReportType?.Trim(),
            SampleType = dto.SampleType?.Trim(),
            LabelName = dto.LabelName?.Trim(),
            Legends = dto.Legends,
            Price = dto.Price,
        },
        Parameters = dto.Parameters?.Select(parameter => new Parameter()
        {
            // Um tipo novo não tem ensaios já salvos.
            ParameterId = catalogId is null ? null : parameter.ParameterId,
            CatalogId = catalogId,
            ParameterName = parameter.ParameterName?.Trim(),
            InputQuantity = parameter.InputQuantity,
            Unit = TrimToNull(parameter.Unit),
            OfficialDoc = TrimToNull(parameter.OfficialDoc),
            Vmp = TrimToNull(parameter.Vmp),
            Equation = TrimToNull(parameter.Equation),
        }).ToArray() ?? []
    };

    public static AnalysisTypeDtoGet ToAnalysisTypeDto(this Catalog catalog, IEnumerable<Parameter> parameters)
    => new()
    {
        CatalogId = catalog.CatalogId,
        LabelName = catalog.LabelName,
        ReportType = catalog.ReportType,
        SampleType = catalog.SampleType,
        Price = catalog.Price,
        Legends = catalog.Legends,
        Parameters = parameters.Where(parameter => parameter.CatalogId == catalog.CatalogId).ToArray(),
    };

    private static string? TrimToNull(string? text)
    => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
