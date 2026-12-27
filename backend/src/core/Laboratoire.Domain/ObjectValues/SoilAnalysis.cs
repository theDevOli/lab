using Laboratoire.Domain.Entity;

namespace Laboratoire.Domain.ObjectValues;

/// <summary>
/// The soil results that decide liming and fertilizing. A result that was not analyzed is null.
/// </summary>
public sealed record SoilAnalysis(double? Phosphorus, double? Potassium, double? BaseSaturation, double? Ctc)
{
    public static SoilAnalysis From(IEnumerable<TableOutput>? outputs)
    {
        double? ResultOf(string parameterName)
        => outputs?.FirstOrDefault(output => output.ParameterName == parameterName)?.Result;

        return new SoilAnalysis(
            ResultOf("Fósforo"),
            ResultOf("Potássio"),
            ResultOf("V-Índice de Saturação de Bases"),
            ResultOf("CTC"));
    }
}
