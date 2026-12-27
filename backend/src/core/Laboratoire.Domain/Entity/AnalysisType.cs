using System.Text.RegularExpressions;
using Laboratoire.Domain.ObjectValues;

namespace Laboratoire.Domain.Entity;

/// <summary>
/// A kind of report: the catalog entry together with the parameters that it measures.
/// </summary>
public class AnalysisType
{
    public Catalog Catalog { get; set; } = new();
    public Parameter[] Parameters { get; set; } = [];

    public bool HasSameLabel(Catalog other)
    => other.CatalogId != Catalog.CatalogId
        && string.Equals(other.LabelName?.Trim(), Catalog.LabelName?.Trim(), StringComparison.CurrentCultureIgnoreCase);

    public bool Drops(IEnumerable<Parameter> saved)
    => saved.Any(old => Parameters.All(parameter => parameter.ParameterId != old.ParameterId));

    /// <summary>
    /// Explains what would make the report fail or come out wrong. Null when there is nothing to fix.
    /// </summary>
    public string? FindProblem()
    {
        if (Parameters.Length == 0)
            return "Cadastre pelo menos um ensaio.";

        var repeated = Parameters
            .GroupBy(parameter => parameter.ParameterName?.Trim().ToLower())
            .FirstOrDefault(group => group.Count() > 1);
        if (repeated is not null)
            return $"O ensaio \"{repeated.First().ParameterName}\" está repetido.";

        if (Catalog.Legends?.Any(legend => !IsSafeUnit(legend.Unit)) is true)
            return "Legenda: a sigla só aceita as marcações <sub> e <sup>.";

        return Parameters.Select(FindProblem).FirstOrDefault(problem => problem is not null);
    }

    private string? FindProblem(Parameter parameter)
    {
        var name = parameter.ParameterName;

        if (parameter.InputQuantity is < 0 or > 3)
            return $"{name}: escolha como o resultado é digitado.";

        if (parameter.InputQuantity == 0 && !TableOutput.IsCalculated(name))
            return $"{name}: o sistema só calcula {string.Join(", ", TableOutput.CalculatedNames)}. Escolha como o resultado é digitado.";

        if (parameter.InputQuantity == 0 || name is not null && name.Equals("Eficiência da DBO", StringComparison.OrdinalIgnoreCase))
        {
            var missing = TableOutput.GetSources(name)
                .Where(source => !Parameters.Any(other => source.Equals(other.ParameterName, StringComparison.OrdinalIgnoreCase)))
                .ToArray();
            if (missing.Length > 0)
                return $"{name}: para o cálculo, cadastre também {string.Join(", ", missing)}.";
        }

        if (!IsSafeUnit(parameter.Unit))
            return $"{name}: a unidade só aceita as marcações <sub> e <sup>.";

        if (parameter.Vmp is not null && PermittedLimit.Parse(parameter.Vmp) is null)
            return $"{name}: escreva o limite como 10, > 0,2, < 5 ou 5-9. Para ausência, use 0.";

        if (parameter.InputQuantity == 3 && parameter.Equation is null)
            return $"{name}: informe a equação que usa o volume da amostra.";

        if (!parameter.HasValidEquation())
            return $"{name}: a equação não pode ser calculada. Use x, i, f e v, com ponto nos decimais, como x*1.65.";

        return null;
    }

    // Estes textos vão para o laudo sem tratamento, para aceitar cmol<sub>c</sub>.
    private static bool IsSafeUnit(string? unit)
    => unit is null || !Regex.Replace(unit, "</?su[bp]>", "").Contains('<');
}
