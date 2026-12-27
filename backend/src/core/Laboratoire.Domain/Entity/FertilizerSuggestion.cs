using System.Globalization;

namespace Laboratoire.Domain.Entity;

public class FertilizerSuggestion
{
    public string CropName { get; set; } = default!;
    public double? CalagemTon { get; set; }
    public double? CalagemKg { get; set; }
    public int? NitrogenNecessity { get; set; }
    public int? PhosphorusNecessity { get; set; }
    public int? PotassiumNecessity { get; set; }
    // public IEnumerable<NPKFormulation> Formulation { get; set; } = default!;
    public NPKFormulation Base { get; set; } = default!;
    public NPKFormulation Cover { get; set; } = default!;

}

public class NPKFormulation
{
    public const double TarefasPerHectare = 3.3;

    public string? Formulation { get; set; }
    public double? QuantityInHa { get; set; }
    public double? QuantityInTarefa { get; set; }

    public bool IsEmpty()
    => Formulation is null && QuantityInHa is null && QuantityInTarefa is null;

    public int GetNitrogen()
    => int.TryParse(Formulation?.Split('-')[0], out var nitrogen) ? nitrogen : 0;

    /// <summary>
    /// Replaces the calculated values with the informed ones. A quantity left empty follows
    /// the other one or, without it, the nitrogen of the informed formulation.
    /// </summary>
    public NPKFormulation ReplaceWith(NPKFormulation? informed, double? nitrogenNecessity)
    {
        if (informed is null || informed.IsEmpty())
            return this;

        var calculated = informed.Formulation is null
            ? QuantityInHa
            : informed.GetNitrogen() > 0 ? nitrogenNecessity * 100 / informed.GetNitrogen() : null;
        var quantityInHa = informed.QuantityInHa ?? informed.QuantityInTarefa * TarefasPerHectare ?? calculated;

        return new()
        {
            Formulation = informed.Formulation ?? Formulation,
            QuantityInHa = quantityInHa,
            QuantityInTarefa = informed.QuantityInTarefa ?? quantityInHa / TarefasPerHectare
        };
    }

    public string ToText()
    {
        var culture = new CultureInfo("pt-BR");
        return $"{Formulation}, {QuantityInHa?.ToString("F2", culture) ?? "-"} kg/ha, {QuantityInTarefa?.ToString("F2", culture) ?? "-"} kg/tarefa";
    }

    public static NPKFormulation Create(string formulation, double? quantityInHa)
    => new()
    {
        Formulation = formulation,
        QuantityInHa = quantityInHa,
        QuantityInTarefa = quantityInHa / TarefasPerHectare
    };
}
