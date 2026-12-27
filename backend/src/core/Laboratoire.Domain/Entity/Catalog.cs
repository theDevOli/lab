using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Laboratoire.Domain.Entity;

public class Catalog
{
    [Required]
    public int? CatalogId { get; set; }
    [Required]
    public string? ReportType { get; set; }
    [Required]
    public string? SampleType { get; set; }
    [Required]
    public string? LabelName { get; set; }
    [Required]
    public Legend[]? Legends { get; set; }
    [Required]
    [Range(0.0, 999.99)]
    public decimal? Price { get; set; }

    /// <summary>
    /// The name that a report type has in the files of Views/Report.
    /// </summary>
    public static string GetLayoutName(string? labelName)
    {
        if (labelName?.Contains("Efluente", StringComparison.InvariantCultureIgnoreCase) ?? false)
            return "efluente";

        var text = new string((labelName ?? string.Empty)
            .Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .ToArray());

        text = Regex.Replace(text, @"[^\w\s-]", " ");
        text = Regex.Replace(text, @"\b\w{1,2}\b", "");
        text = Regex.Replace(text, @"\s+", " ").Trim();

        return text.Replace(" ", "_").ToLowerInvariant();
    }

    public override bool Equals(object? obj)
    {
        if (obj is null || obj.GetType() != this.GetType())
            return false;

        Catalog other = (Catalog)obj;

        return this.CatalogId == other.CatalogId
        && this.ReportType == other.ReportType
        && this.SampleType == other.SampleType;
    }

    public override int GetHashCode()
    => HashCode.Combine(CatalogId, ReportType, SampleType);
}
