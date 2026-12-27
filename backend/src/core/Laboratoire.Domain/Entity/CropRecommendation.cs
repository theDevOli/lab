using System.Text.Json;
using System.Text.RegularExpressions;

namespace Laboratoire.Domain.Entity;

/// <summary>
/// What was typed for the fertilizer report of a crop. Everything left empty is calculated.
/// </summary>
public class CropRecommendation
{
    public int? CropId { get; set; }
    public NPKFormulation? Base { get; set; }
    public NPKFormulation? Cover { get; set; }

    public bool IsEmpty()
    => (Base is null || Base.IsEmpty()) && (Cover is null || Cover.IsEmpty());

    /// <summary>
    /// Null when the values can be used.
    /// </summary>
    public string? FindProblem()
    => FindProblem("adubação de plantio", Base) ?? FindProblem("adubação de cobertura", Cover);

    private static string? FindProblem(string stage, NPKFormulation? informed)
    {
        if (informed is null || informed.IsEmpty())
            return null;

        if (informed.Formulation is not null && !Regex.IsMatch(informed.Formulation, @"^\d{1,2}-\d{1,2}-\d{1,2}\z"))
            return $"Insumos, {stage}: escreva a fórmula NPK como 04-14-08.";

        if (informed.QuantityInHa < 0 || informed.QuantityInTarefa < 0)
            return $"Insumos, {stage}: a correção não pode ser negativa.";

        // A quantidade automática é calculada pelo nitrogênio da fórmula.
        return informed.Formulation is not null
            && informed.GetNitrogen() == 0
            && informed.QuantityInHa is null
            && informed.QuantityInTarefa is null
            ? $"Insumos, {stage}: a fórmula não tem nitrogênio, então informe a correção."
            : null;
    }

    public static bool AreSame(IEnumerable<CropRecommendation>? some, IEnumerable<CropRecommendation>? others)
    {
        static string ToText(IEnumerable<CropRecommendation>? items)
        => JsonSerializer.Serialize((items ?? [])
            .Where(item => !item.IsEmpty())
            .OrderBy(item => item.CropId)
            .Select(item => new { item.CropId, Base = item.Base ?? new(), Cover = item.Cover ?? new() }));

        return ToText(some) == ToText(others);
    }
}
