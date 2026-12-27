using System.Text.Json;
using System.Text.Json.Serialization;
using Laboratoire.Application.DTO;
using Laboratoire.Domain.Entity;

namespace Laboratoire.Application.Mapper;

public static class ReportMapper
{
    // Uma conta sem dados suficientes pode dar infinito, que o JSON comum recusa.
    public static readonly JsonSerializerOptions SnapshotOptions = new()
    {
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals
    };

    public static Rectification[] ToRectifications(this string? json)
    => json is null ? [] : JsonSerializer.Deserialize<Rectification[]>(json) ?? [];

    public static Report ToReport(this ReportDtoAdd dto)
    => new Report()
    {
        ReportId = default,
        Results = dto?.Results
    };
    public static ReportPatch ToReportPatch(this ReportDtoAdd dto,Guid? reportId)
    => new ReportPatch()
    {
        ReportId = reportId,
        ProtocolId = dto?.ProtocolId,
        Results = dto?.Results,
        // Description = dto.De
    };

    public static Report FromDb(this ReportDtoDb dto)
    => new Report()
    {
        ReportId = dto.ReportId,
        Results = dto.Results?
        .Select(res => JsonSerializer.Deserialize<ReportResult>(res))
        .ToArray()!
    };
    public static ReportDtoDb ToDb(this Report report)
    => new ReportDtoDb()
    {
        ReportId = report.ReportId,
        Results = report.Results?
        .Select(res => JsonSerializer.Serialize(res))
        .ToArray()
    };

    public static ReportPDF FromDb(this ReportDtoPDFDb dto)
    {
        var pdf = new ReportPDF()
        {
            ProtocolId = dto?.ProtocolId,
            Results = dto?.Results?
            .Select(result => JsonSerializer.Deserialize<ReportResult>(result))
            .ToArray()!,
            ClientName = dto?.ClientName,
            ClientTaxId = dto?.ClientTaxId,
            ClientEmail = dto?.ClientEmail,
            ClientPhone = dto?.ClientPhone,
            Registration = dto?.Registration,
            PropertyName = dto?.PropertyName,
            Location = dto?.Location,
            Area = dto?.Area,
            Ccir = dto?.Ccir,
            ItrNirf = dto?.ItrNirf,
            Cei = dto?.Cei,
            CatalogId = dto?.CatalogId,
            ReportType = dto?.ReportType,
            SampleType = dto?.SampleType,
            LabelName=dto?.LabelName,
            Outputs = default,
            EntryDate = dto?.EntryDate,
            ReportDate = dto?.ReportDate,
            Legends = dto?.Legends?
                .Select(legend => JsonSerializer.Deserialize<Legend>(legend))
                .ToArray()!,
            IsCollectedByClient = dto?.IsCollectedByClient,
            Snapshot = dto?.Snapshot is null ? null : JsonSerializer.Deserialize<ReportSnapshot>(dto.Snapshot, SnapshotOptions),
            Rectifications = dto?.Rectifications.ToRectifications() ?? [],
            QRCode = default,
            Suggestions = default
        };

        return pdf;
    }
    public static Report ToReport(this ReportPatch dto)
    => new Report()
    {
        ReportId = dto.ReportId,
        Results = dto?.Results
    };
}