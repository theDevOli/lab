using System.ComponentModel.DataAnnotations;
using Laboratoire.Domain.ObjectValues;

namespace Laboratoire.Domain.Entity;

public class Fertilizer
{
    [Required]
    public int? FertilizerId { get; set; }
    [Required]
    public int? Nitrogen { get; set; }
    [Required]
    public int? Phosphorus { get; set; }
    [Required]
    public int? Potassium { get; set; }
    [Required]
    public bool? IsAvailable { get; set; }
    [Required]
    public string? Proportion { get; set; }

    public Npk ToNpk()
    => new(Nitrogen, Phosphorus, Potassium);

    public string GetFormulation()
    => ToNpk().ToString();

    /// <summary>
    /// Chooses the fertilizer with the same proportion as the necessity; without one, the first whose
    /// formulation repeats two of its numbers; and, at last, the first of the list.
    /// </summary>
    public static Fertilizer ChooseFor(Npk necessity, IEnumerable<Fertilizer> fertilizers)
    {
        var proportion = necessity.Simplify();

        return fertilizers.FirstOrDefault(fertilizer => fertilizer.Proportion == proportion.ToString())
        ?? fertilizers.FirstOrDefault(fertilizer => fertilizer.ToNpk().MatchesTwoOf(proportion))
        ?? fertilizers.First();
    }
}
