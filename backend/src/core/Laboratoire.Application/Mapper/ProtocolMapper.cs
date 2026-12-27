using System.Text.Json;
using Laboratoire.Application.DTO;
using Laboratoire.Domain.Entity;

namespace Laboratoire.Application.Mapper;

public static class ProtocolMapper
{
    public static Protocol ToProtocol(this ProtocolDtoAdd dto)
    => new Protocol()
    {
        ProtocolId = default,
        CashFlowId = default,
        ReportId = default,
        ClientId = dto.ClientId,
        PropertyId = dto.PropertyId,
        // OfficeId = dto.OfficeId,
        PartnerId = dto.PartnerId,
        CatalogId = dto.CatalogId,
        EntryDate = dto.EntryDate,
        ReportDate = dto.ReportDate,
        IsCollectedByClient = dto.IsCollectedByClient,
    };

    public static Protocol ToProtocol(this ProtocolDtoUpdate dto)
    => new Protocol()
    {
        ProtocolId = dto.ProtocolId,
        CashFlowId = dto.CashFlowId,
        ReportId = dto.ReportId,
        ClientId = dto.ClientId,
        // OfficeId = dto.OfficeId,
        PropertyId = dto.PropertyId,
        PartnerId = dto.PartnerId,
        CatalogId = dto.CatalogId,
        EntryDate = dto.EntryDate,
        ReportDate = dto.ReportDate,
        IsCollectedByClient = dto.IsCollectedByClient,
    };

    public static ProtocolDtoDisplay ToProtocolDisplay(this ProtocolDtoDisplayDb d, IEnumerable<CropsNormalization> crops)
    => new()
    {
        ProtocolId = d.ProtocolId,
        CashFlowId = d.CashFlowId,
        ReportId = d.ReportId,
        EntryDate = d.EntryDate,
        ReportDate = d.ReportDate,
        IsCollectedByClient = d.IsCollectedByClient,
        TransactionId = d.TransactionId,
        TotalPaid = d.TotalPaid,
        PaymentDate = d.PaymentDate,
        ClientId = d.ClientId,
        ClientName = d.ClientName,
        ClientTaxId = d.ClientTaxId,
        PropertyId = d.PropertyId,
        StateId = d.StateId,
        StateCode = d.StateCode,
        PropertyName = d.PropertyName,
        City = d.City,
        PostalCode = d.PostalCode,
        Area = d.Area,
        Ccir = d.Ccir,
        ItrNirf = d.ItrNirf,
        OfficeId = d.OfficeId,
        PartnerId = d.PartnerId,
        PartnerName = d.PartnerName,
        CatalogId = d.CatalogId,
        Price = d.Price,
        ReportType = d.ReportType,
        Results = d.Results?
            .Select(result => JsonSerializer.Deserialize<ReportResult>(result))
            .ToArray()!,
        Crops = crops.Select(crop => crop.CropId).ToArray(),
        Recommendations = crops
            .Select(crop => crop.Recommendation)
            .OfType<CropRecommendation>()
            .ToArray(),
    };

    public static Protocol ToProtocol(this ProtocolDtoPatch dto)
    => new Protocol()
    {
        ProtocolId = dto.ProtocolId,
        CashFlowId = default,
        ReportId = default,
        ClientId = default,
        PropertyId = default,
        // OfficeId = dto.OfficeId,
        PartnerId = dto.PartnerId,
        CatalogId = default,
        EntryDate = dto.EntryDate,
        ReportDate = dto.ReportDate,
        IsCollectedByClient = dto.IsCollectedByClient,
    };

    public static Protocol ToProtocol(this ReportDtoReset dto)
    => new Protocol()
    {
        ProtocolId = dto.ProtocolId,
        CashFlowId = default,
        ReportId = default,
        ClientId = default,
        PropertyId = default,
        // OfficeId = default,
        PartnerId = default,
        CatalogId = dto.CatalogId,
        EntryDate = default,
        ReportDate = default,
        IsCollectedByClient = default,
    };

    // public static Report ToReport(this ProtocolDtoUpdate dto)
    // =>
    //  new Report()
    //  {
    //      ReportId = dto.ReportId,
    //      Results = dto.Results
    //  };
    public static (ReportDtoAdd, Report) ToReport(this ProtocolDtoUpdate dto)
    => (new ReportDtoAdd()
    {
        ProtocolId = dto?.ProtocolId,
        Results = dto?.Results
    },
     new Report()
     {
         ReportId = dto?.ReportId,
         Results = dto?.Results
     });

    public static Protocol ToProtocol(this ProtocolDtoUpdateCashFlow dto)
    => new Protocol()
    {
        ProtocolId = dto.ProtocolId,
        CashFlowId = dto.CashFlowId,
        ReportId = default,
        ClientId = default,
        PropertyId = default,
        // OfficeId = default,
        PartnerId = default,
        CatalogId = default,
        EntryDate = default,
        ReportDate = default,
        IsCollectedByClient = default,
    };
}
