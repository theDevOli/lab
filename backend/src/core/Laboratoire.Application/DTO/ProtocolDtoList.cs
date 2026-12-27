namespace Laboratoire.Application.DTO;

// Uma linha da lista: só o que a tabela mostra e o que o download do laudo confere.
public sealed class ProtocolDtoList
{
    public string? ProtocolId { get; set; }
    public Guid? ReportId { get; set; }
    public int? CashFlowId { get; set; }
    public int? CatalogId { get; set; }
    public DateTime? EntryDate { get; set; }
    public DateTime? ReportDate { get; set; }
    public decimal? Price { get; set; }
    public decimal? TotalPaid { get; set; }
    public string? ClientName { get; set; }
    public string? ClientTaxId { get; set; }
    public string? PropertyName { get; set; }
    public string? City { get; set; }
    public string? StateCode { get; set; }
    public string? Area { get; set; }
    public string? PartnerName { get; set; }
    public bool HasResults { get; set; }
}
