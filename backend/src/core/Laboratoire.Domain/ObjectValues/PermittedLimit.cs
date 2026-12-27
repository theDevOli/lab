using System.Globalization;
using System.Text.RegularExpressions;

namespace Laboratoire.Domain.ObjectValues;

/// <summary>
/// The permitted value (VMP) of a parameter, written as "10", "&gt; 0.2", "&lt; 5", "5-9" or "&gt; 5 e &lt; 9".
/// </summary>
public sealed record PermittedLimit(double? Minimum, double? Maximum)
{
    private const string Number = @"(\d+(?:[.,]\d+)?)";
    private static readonly Regex Single = new($@"^([<>]?)\s*{Number}$");
    private static readonly Regex Range = new($@"^{Number}\s*-\s*{Number}$|^>\s*{Number}\s*e\s*<\s*{Number}$");

    public static PermittedLimit? Parse(string? text)
    {
        text = text?.Trim() ?? string.Empty;

        var single = Single.Match(text);
        if (single.Success)
        {
            var value = ToDouble(single.Groups[2].Value);
            return single.Groups[1].Value == ">" ? new(value, null) : new(null, value);
        }

        var range = Range.Match(text);
        if (!range.Success)
            return null;

        var first = range.Groups[1].Success ? 1 : 3;
        return new(ToDouble(range.Groups[first].Value), ToDouble(range.Groups[first + 1].Value));
    }

    public bool Allows(double result)
    => !(result < Minimum || result > Maximum);

    // O limite pode vir com ponto ou vírgula, seja qual for o idioma do servidor.
    private static double ToDouble(string number)
    => double.Parse(number.Replace(',', '.'), CultureInfo.InvariantCulture);
}
