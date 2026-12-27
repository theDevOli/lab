using System.ComponentModel.DataAnnotations;

namespace Laboratoire.Domain.Entity;

/// <summary>
/// The results of one protocol inside a batch, such as an imported file.
/// </summary>
public class ProtocolResults
{
    [Required]
    public string? ProtocolId { get; set; }
    [Required]
    public ReportResult[]? Results { get; set; }

    /// <summary>
    /// Explains why these results do not fit the report type. Null when they are complete.
    /// </summary>
    public string? FindProblem(IEnumerable<Parameter> parameters)
    {
        var typed = parameters.Where(parameter => parameter.InputQuantity > 0).ToArray();
        var results = Results ?? [];

        if (typed.Length == 0)
            return $"{ProtocolId}: este tipo de laudo não tem resultados para digitar.";

        if (results.Length != results.DistinctBy(result => result.ParameterId).Count()
            || results.Any(result => typed.All(parameter => parameter.ParameterId != result.ParameterId)))
            return $"{ProtocolId}: há resultado que não é deste tipo de laudo.";

        foreach (var parameter in typed)
        {
            var result = results.FirstOrDefault(result => result.ParameterId == parameter.ParameterId);
            double?[] values = [result?.ValueA, result?.ValueB, result?.ValueC];
            var quantity = Math.Min(parameter.InputQuantity!.Value, values.Length);

            if (values.Take(quantity).Any(value => value is null))
                return $"{ProtocolId}: falta o resultado de {parameter.ParameterName}.";
            if (values.Skip(quantity).Any(value => value is not null))
                return $"{ProtocolId}: há valores demais em {parameter.ParameterName}.";
            if (values.Any(value => value < 0))
                return $"{ProtocolId}: o resultado de {parameter.ParameterName} não pode ser negativo.";
        }

        return null;
    }
}
