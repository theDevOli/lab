using System.ComponentModel.DataAnnotations;
using Laboratoire.Domain.Utils;

namespace Laboratoire.Domain.Entity;

public class Protocol
{
    public const int SpotPropertyId = 1;
    private const int SpotCatalogId = 2;
    private const int DaysToReport = 3;

    [Required]
    public string? ProtocolId { get; set; }
    public int? CashFlowId { get; set; }
    public Guid? ReportId { get; set; }
    [Required]
    public Guid? ClientId { get; set; }
    [Required]
    public int? PropertyId { get; set; }
    // public Guid? OfficeId { get; set; }
    public Guid? PartnerId { get; set; }
    [Required]
    public int? CatalogId { get; set; }
    [Required]
    public DateTime? EntryDate { get; set; }
    [DateGreaterThan("EntryDate")]
    public DateTime? ReportDate { get; set; }
    [Required]
    public bool? IsCollectedByClient { get; set; }

    public override bool Equals(object? obj)
    {
        if (obj is null || obj.GetType() != this.GetType())
            return false;
        var other = (Protocol)obj;

        return other.ClientId == this.ClientId
        && other.PropertyId == this.PropertyId
        && other.CashFlowId == this.CashFlowId
        && other.EntryDate == this.EntryDate;
    }
    public bool IsNotSameCatalog(object? obj)
    {
        if (obj is null || obj.GetType() != this.GetType())
            return false;
        var other = (Protocol)obj;

        return other.CatalogId != this.CatalogId;
    }

    public bool HasSameReportData(Protocol other)
    => other.ClientId == ClientId
    && other.PropertyId == PropertyId
    && other.PartnerId == PartnerId
    && other.CatalogId == CatalogId
    && other.EntryDate?.Date == EntryDate?.Date
    && other.ReportDate?.Date == ReportDate?.Date
    && other.IsCollectedByClient == IsCollectedByClient;

    public bool ToAddCashFlow()
    => CashFlowId is null;

    public override int GetHashCode()
    => HashCode.Combine(this.ClientId, this.PropertyId);

    public CashFlow CreateCashFlow(int? transactionId, decimal? totalPaid, DateTime? paymentDate)
    => CashFlow.ForProtocol(this, transactionId, totalPaid, paymentDate);

    public CropsNormalization[]? LinkCrops(IEnumerable<int?>? cropIds, IEnumerable<CropRecommendation>? recommendations = null)
    => cropIds?.Select(cropId => new CropsNormalization()
    {
        ProtocolId = ProtocolId,
        CropId = cropId,
        Recommendation = recommendations?.FirstOrDefault(item => item.CropId == cropId && !item.IsEmpty())
    }).ToArray();

    /// <summary>
    /// Creates a protocol that only reserves a number, to be filled in later.
    /// </summary>
    public static Protocol CreateSpot(Guid? clientId, int propertyId, DateTime entryDate)
    => new()
    {
        ClientId = clientId,
        PropertyId = propertyId,
        CatalogId = SpotCatalogId,
        EntryDate = entryDate,
        ReportDate = entryDate.AddDays(DaysToReport),
        IsCollectedByClient = true
    };
}
