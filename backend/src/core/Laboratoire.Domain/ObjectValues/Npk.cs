namespace Laboratoire.Domain.ObjectValues;

/// <summary>
/// Quantities of nitrogen, phosphorus and potassium, in this order.
/// </summary>
public sealed record Npk(int? Nitrogen, int? Phosphorus, int? Potassium)
{
    /// <summary>
    /// Divides the three quantities by the smallest one that is not zero.
    /// </summary>
    public Npk Simplify()
    {
        var smallest = new[] { Nitrogen, Phosphorus, Potassium }.Where(quantity => quantity != 0).Min();

        return new Npk(Nitrogen / smallest, Phosphorus / smallest, Potassium / smallest);
    }

    public bool MatchesTwoOf(Npk other)
    {
        var sameNitrogen = Nitrogen == other.Nitrogen;
        var samePhosphorus = Phosphorus == other.Phosphorus;
        var samePotassium = Potassium == other.Potassium;

        return (samePhosphorus && samePotassium)
        || (sameNitrogen && samePhosphorus)
        || (sameNitrogen && samePotassium);
    }

    public override string ToString()
    => $"{Nitrogen}-{Phosphorus}-{Potassium}";
}
