using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Laboratoire.Domain.ObjectValues;

namespace Laboratoire.Domain.Entity;

public class ReportPDF
{
    const string _emptyData = "Não informado";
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
    [JsonIgnore]
    public string? QRCode { get; set; }
    // public IEnumerable<Crop>? Crops { get; set; }
    public IEnumerable<FertilizerSuggestion>? Suggestions { get; set; }

    public int?[] CropIds { get; set; } = [];
    public string?[]? CropNames { get; set; }
    public CropRecommendation[] Recommendations { get; set; } = [];

    // Nulo enquanto o laudo não foi emitido.
    [JsonIgnore]
    public ReportSnapshot? Snapshot { get; set; }
    [JsonIgnore]
    public Rectification[] Rectifications { get; set; } = [];
    [JsonIgnore]
    public Parameter[] Parameters { get; private set; } = [];

    /// <summary>
    /// Fills the results table. An issued report keeps the type that it was issued with.
    /// </summary>
    public void FillOutputs(IEnumerable<Parameter> currentParameters)
    {
        Parameters = currentParameters.ToArray();

        // Trocar o protocolo de tipo refaz o laudo com o tipo novo.
        if (Snapshot is not null && Snapshot.Report.CatalogId == CatalogId)
        {
            ReportType = Snapshot.Report.ReportType;
            SampleType = Snapshot.Report.SampleType;
            LabelName = Snapshot.Report.LabelName;
            Legends = Snapshot.Report.Legends;
            // Um ensaio criado depois só entra se tiver resultado neste laudo.
            var added = Parameters.Where(parameter =>
                !Snapshot.Parameters.Contains(parameter)
                && Results?.Any(result => result.ParameterId == parameter.ParameterId) is true);
            Parameters = [.. Snapshot.Parameters, .. added];
        }

        Outputs = TableOutput.Parse(Results, Parameters);
    }

    public bool HasResults()
    => Results?.Length > 0;

    public bool CanIssue(DateTime today)
    => Snapshot is null && HasResults() && IsReleased(today);

    public ReportSnapshot ToSnapshot()
    => new() { Report = this, Parameters = Parameters };

    /// <summary>
    /// Compares what would be printed now with what was issued.
    /// </summary>
    public RectificationChange[] FindChanges()
    {
        if (Snapshot is null || !HasResults())
            return [];

        var issued = Snapshot.Print();
        var changes = new List<RectificationChange>();
        void Compare(string field, string? before, string? after, bool isPersonal = false)
        {
            if ((before ?? "") != (after ?? ""))
                changes.Add(new() { Field = field, Before = before, After = after, IsPersonal = isPersonal });
        }
        string? ToText(DateTime? date) => date?.ToString("dd'/'MM'/'yyyy");
        string? ToTons(FertilizerSuggestion suggestion) => suggestion.CalagemTon?.ToString("F2", new CultureInfo("pt-BR"));
        string? ToCollector(bool? byClient) => byClient is null ? null : byClient.Value ? "cliente" : "laboratório";

        Compare("Cliente", issued.ClientName, ClientName, true);
        Compare("CPF/CNPJ", issued.ClientTaxId, ClientTaxId, true);
        Compare("Telefone", issued.ClientPhone, ClientPhone, true);
        Compare("Endereço", issued.Location, Location, true);
        Compare("Área", issued.Area, Area, true);
        Compare("CCIR", issued.Ccir, Ccir, true);
        Compare("ITR / NIRF", issued.ItrNirf, ItrNirf, true);
        Compare("CEI", issued.Cei, Cei, true);
        Compare("Matrícula", issued.Registration, Registration, true);
        Compare("Data de entrada", ToText(issued.EntryDate), ToText(EntryDate));
        Compare("Data do laudo", ToText(issued.ReportDate), ToText(ReportDate));
        Compare("Coleta feita por", ToCollector(issued.IsCollectedByClient), ToCollector(IsCollectedByClient));

        if (!CropIds.ToHashSet().SetEquals(issued.CropIds))
            changes.Add(new() { Field = "Culturas", Before = issued.GetCropNames(), After = GetCropNames() });

        if (issued.CatalogId != CatalogId)
        {
            Compare("Tipo de laudo", issued.LabelName, LabelName);
            return [.. changes];
        }

        if (ReportResult.AreSame(issued.Results, Results))
            Outputs = issued.Outputs;

        foreach (var output in Outputs ?? [])
            Compare(output.ParameterName!,
                issued.Outputs?.FirstOrDefault(other => other.ParameterName == output.ParameterName)?.GetResult(),
                output.GetResult());

        // A recomendação só é refeita quando muda aquilo de que ela depende.
        var isSameInformed = CropRecommendation.AreSame(issued.Recommendations, Recommendations);
        if (isSameInformed
            && issued.CropIds.ToHashSet().SetEquals(CropIds)
            && ReportResult.AreSame(issued.Results, Results))
            Suggestions = issued.Suggestions ?? Suggestions;
        // A cópia feita pelo script do banco não tem os valores calculados para comparar.
        else if (HasFertilizerReport() && (issued.Suggestions is not null || !isSameInformed))
            foreach (var suggestion in Suggestions ?? [])
            {
                // Uma cultura nova já aparece na lista de culturas.
                if (issued.CropNames?.Contains(suggestion.CropName) is not true)
                    continue;

                var before = issued.Suggestions?.FirstOrDefault(other => other.CropName == suggestion.CropName);
                Compare($"{suggestion.CropName}, calagem (ton/ha)", before is null ? ToTons(suggestion) : ToTons(before), ToTons(suggestion));
                Compare($"{suggestion.CropName}, adubação de plantio", before?.Base.ToText(), suggestion.Base.ToText());
                Compare($"{suggestion.CropName}, adubação de cobertura", before?.Cover.ToText(), suggestion.Cover.ToText());
            }

        return [.. changes];
    }

    private string? GetCropNames()
    => CropNames is null || CropNames.Length == 0 ? null : string.Join(", ", CropNames);

    // Um laudo sem data não tem com o que comparar e continua liberado.
    public bool IsReleased(DateTime today)
    => ReportDate is null || ReportDate.Value.Date <= today.Date;

    // Só estes tipos imprimem o Relatório de Uso de Insumos.
    public bool HasFertilizerReport()
    => ReportType is "Físico-Química" or "Química" && Suggestions?.Any() is true;

    public void SuggestFertilizers(IEnumerable<Crop> crops, IEnumerable<Fertilizer> fertilizers)
    {
        var soil = SoilAnalysis.From(Outputs);
        Suggestions = crops.Select(crop => crop.SuggestFertilizer(
            soil, fertilizers, Recommendations.FirstOrDefault(item => item.CropId == crop.CropId))).ToList();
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

    private TableOutput? FindOutput(string name)
    => Outputs?.FirstOrDefault(output => string.Equals(output.ParameterName, name, StringComparison.OrdinalIgnoreCase));

    public string? GetDeionizedNote()
    => FindOutput("Condutividade Elétrica")?.Result is > 0 and < 10
        ? "Como o valor da condutividade elétrica é menor que 10 µS/cm, afirma-se que a água é deionizada."
        : null;

    /// <summary>
    /// Explains the irrigation classes: C1 to C4 for salinity and S1 to S4 for sodium. Null when there is no class.
    /// </summary>
    public string? GetIrrigationConclusion()
    {
        var salinity = FindOutput("Salinidade")?.ResultStr switch
        {
            "C1" => "A amostra analisada pode ser utilizada para irrigação na maioria das culturas e em diversos tipos de solo, apresentando baixa probabilidade de causar problemas de salinização.",
            "C2" => "A amostra é adequada para irrigação desde que haja um grau moderado de lixiviação do solo. Cultivos com resistência moderada ao sal podem ser irrigados sem a necessidade de práticas especiais de controle da salinidade na maioria dos casos.",
            "C3" => "A amostra não deve ser usada em solos com drenagem insuficiente. Mesmo em solos bem drenados, são necessárias práticas específicas de manejo da salinidade. É indicada apenas para plantas com alta tolerância ao sal.",
            "C4" => "A amostra não é recomendada para uso em condições normais de irrigação. Seu uso é restrito a situações excepcionais, como solos altamente permeáveis e cultivos que apresentam grande resistência aos sais.",
            _ => null,
        };
        var sodium = FindOutput("Sodicidade")?.ResultStr switch
        {
            "S1" => "Esta água é adequada para irrigação em quase todos os tipos de solo, apresentando baixo risco de provocar problemas de salinização ou sodificação.",
            "S2" => "Recomenda-se o uso dessa água apenas em solos de textura arenosa ou orgânica, que possuem boa drenagem. Nos solos de textura mais fina (como os argilosos), o sódio pode ser prejudicial, podendo causar danos à estrutura do solo.",
            "S3" => "O uso desta água pode aumentar os níveis de sódio trocável na maioria dos solos, o que pode ser tóxico para as plantas. Para mitigar esse risco, são necessárias práticas especiais de manejo, como drenagem eficaz, facilidade de lavagem do solo e aplicação de matéria orgânica.",
            "S4" => "Essa água não é indicada para irrigação, a menos que a salinidade seja baixa ou moderada, ou que sejam utilizados tratamentos corretivos, como a aplicação de gesso, para tornar o uso dessa água viável.",
            _ => null,
        };

        return salinity is null && sodium is null ? null : $"{salinity} {sodium}".Trim();
    }

    public string ToCei()
    {
        if (Cei is null)
            return _emptyData;

        return Regex.Replace(Cei, @"(\d{2})(\d{3})(\d{5})(\d{2})", "$1.$2.$3/$4");
    }
}
