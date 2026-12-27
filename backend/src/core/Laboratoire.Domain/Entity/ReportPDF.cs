using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Laboratoire.Domain.ObjectValues;

namespace Laboratoire.Domain.Entity;

public class ReportPDF
{
    readonly string _emptyData = string.Concat(Enumerable.Repeat("*", 6));
    [Required]
    public string? ProtocolId { get; set; }
    [Required]
    public ReportResult[]? Results { get; set; }
    [Required]
    public string? ClientName { get; set; }
    [Required]
    public string? ClientTaxId { get; set; }
    [EmailAddress]
    public string? ClientEmail { get; set; }
    [RegularExpression(@"^(\(?\d{2}\)?\s?)?\d{5}-?\d{4}$")]
    public string? ClientPhone { get; set; }
    [Required]
    public string? PropertyName { get; set; }
    public string? Registration { get; set; }
    public string? Location { get; set; }
    public string? Area { get; set; }
    public string? Ccir { get; set; }
    public string? ItrNirf { get; set; }
    [Length(12, 12)]
    public string? Cei { get; set; }
    [Required]
    public int? CatalogId { get; set; }
    [Required]
    public string? ReportType { get; set; }
    [Required]
    public string? SampleType { get; set; }
    [Required]
    public string? LabelName { get; set; }
    [Required]
    public IEnumerable<TableOutput>? Outputs { get; set; }
    [Required]
    public DateTime? EntryDate { get; set; }
    [Required]
    public DateTime? ReportDate { get; set; }
    [Required]
    public Legend[]? Legends { get; set; }
    [Required]
    public bool? IsCollectedByClient { get; set; }
    public string? QRCode { get; set; }
    // public IEnumerable<Crop>? Crops { get; set; }
    public IEnumerable<FertilizerSuggestion>? Suggestions { get; set; }

    // Um laudo sem data não tem com o que comparar e continua liberado.
    public bool IsReleased(DateTime today)
    => ReportDate is null || ReportDate.Value.Date <= today.Date;

    public void SuggestFertilizers(IEnumerable<Crop> crops, IEnumerable<Fertilizer> fertilizers)
    {
        var soil = SoilAnalysis.From(Outputs);
        Suggestions = crops.Select(crop => crop.SuggestFertilizer(soil, fertilizers)).ToList();
    }

    public string ToTaxId()
    {
        if (ClientTaxId == null || ClientTaxId.Length < 11)
            return _emptyData;

        if (ClientTaxId.Length == 11)
            return $"{ClientTaxId.Substring(0, 3)}.{ClientTaxId.Substring(3, 3)}.{ClientTaxId.Substring(6, 3)}-{ClientTaxId.Substring(9, 2)}";

        if (ClientTaxId.Length == 14)
            return $"{ClientTaxId.Substring(0, 2)}.{ClientTaxId.Substring(2, 3)}.{ClientTaxId.Substring(5, 3)}/{ClientTaxId.Substring(8, 4)}-{ClientTaxId.Substring(12, 2)}";

        return _emptyData;
    }

    public string ToPhone()
    {
        if (ClientPhone is null)
            return _emptyData;

        return $"({ClientPhone.Substring(0, 2)}) {ClientPhone.Substring(2, 1)} {ClientPhone.Substring(3, 4)}-{ClientPhone.Substring(7, 4)}";
    }

    public string ToCcir()
    {
        if (Ccir is null)
            return _emptyData;

        var digits = Regex.Replace(Ccir, @"\D", "");

        return digits.Length switch
        {
            <= 3 => Regex.Replace(Ccir, @"(\d{3})", "$1"),
            <= 6 => Regex.Replace(Ccir, @"(\d{3})(\d{3})", "$1.$2"),
            <= 9 => Regex.Replace(Ccir, @"(\d{3})(\d{3})(\d{3})", "$1.$2.$3"),
            <= 11 => Regex.Replace(Ccir, @"(\d{3})(\d{3})(\d{3})(\d{2})", "$1.$2.$3-$4"),
            _ => Regex.Replace(Ccir, @"(\d{3})(\d{3})(\d{3})(\d{3})(\d{1})", "$1.$2.$3.$4-$5")
        };
    }
    public string ToItrNirf()
    {
        if (ItrNirf is null)
            return _emptyData;

        return Regex.Replace(ItrNirf, @"(\d{1})(\d{3})(\d{3})(\d{1})", "$1.$2.$3-$4");
    }

    /// <summary>
    /// Compares the results with the permitted limits. Null when there is nothing to compare.
    /// </summary>
    public string? GetConclusion()
    {
        var limited = Outputs?.Where(output => output.HasLimit()).ToArray() ?? [];
        if (limited.Length == 0 || Results is null || Results.Length == 0)
            return null;

        var documents = limited
            .Select(output => output.OfficialDoc)
            .Where(document => document is not null && document != "-")
            .Distinct()
            .ToArray();
        var standard = documents.Length == 0
            ? "os limites permitidos"
            : $"os limites permitidos ({string.Join("; ", documents)})";

        var outOfRange = limited
            .Where(output => output.IsParameterOutVmp())
            .Select(output => output.ParameterName)
            .ToArray();
        var names = string.Join(", ", outOfRange);

        var conclusion = outOfRange.Length switch
        {
            0 => $"Os valores apresentados estão de acordo com {standard}.",
            1 => $"Os valores apresentados estão de acordo com {standard}, com exceção para o parâmetro ({names}).",
            _ => $"Os valores apresentados estão de acordo com {standard}, com exceção para os parâmetros ({names}).",
        };
        if (outOfRange.Length == Outputs!.Count())
            conclusion = $"Todos os valores apresentados ({names}) não estão de acordo com {standard}.";

        return Outputs!.Any(output => output.GetResult() == "ND")
            ? $"{conclusion} Os demais valores não detectados são devido à ausência destes elementos na amostragem ou à baixa concentração dos mesmos, de maneira que não possam ser detectados pela metodologia analítica."
            : conclusion;
    }

    public string ToCei()
    {
        if (Cei is null)
            return _emptyData;

        return Regex.Replace(Cei, @"(\d{2})(\d{3})(\d{5})(\d{2})", "$1.$2.$3/$4");
    }
}
