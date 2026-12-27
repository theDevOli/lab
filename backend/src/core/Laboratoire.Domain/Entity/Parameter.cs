
using System.ComponentModel.DataAnnotations;
using NCalc;

namespace Laboratoire.Domain.Entity;

public class Parameter
{
    [Required]
    public int? ParameterId { get; set; }
    [Required]
    public int? CatalogId { get; set; }
    [Required]
    public string? ParameterName { get; set; }
    [Required]
    public string? Unit { get; set; }
    [Required]
    public int? InputQuantity { get; set; }
    public string? OfficialDoc { get; set; }
    public string? Vmp { get; set; }
    public string? Equation { get; set; }

    /// <summary>
    /// Tries the equation with only the values that the user will type for this parameter.
    /// </summary>
    public bool HasValidEquation()
    {
        if (Equation is null)
            return true;

        try
        {
            var expression = new Expression(Equation);
            expression.Parameters["x"] = 1.5;
            expression.Parameters["i"] = 2.5;
            // O valor final da eficiência da DBO vem de outro ensaio.
            if (InputQuantity > 1 || TableOutput.IsCalculated(ParameterName))
                expression.Parameters["f"] = 4.0;
            if (InputQuantity > 2)
                expression.Parameters["v"] = 5.5;

            return expression.Evaluate() is int or long or decimal or double or float;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public override bool Equals(object? obj)
    {
        if (obj is null || obj.GetType() != this.GetType())
            return false;

        Parameter other = (Parameter)obj;

        return this.ParameterId == other.ParameterId
        && this.CatalogId == other.CatalogId;
    }

    public override int GetHashCode()
    => HashCode.Combine(ParameterId, CatalogId);
}
