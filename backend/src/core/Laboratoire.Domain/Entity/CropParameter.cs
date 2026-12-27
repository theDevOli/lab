using System.Text.Json.Serialization;

namespace Laboratoire.Domain.Entity;

public class CropParameter
{
    [JsonPropertyName("min")]
    public int Min { get; set; }
    [JsonPropertyName("med")]
    public int Med { get; set; }
    [JsonPropertyName("max")]
    public int Max { get; set; }

    public override bool Equals(object? obj)
    {
        if (obj is null || obj.GetType() != this.GetType())
            return false;

        CropParameter other = (CropParameter)obj!;

        return other.Min == this.Min
            && other.Med == this.Med
            && other.Max == this.Max;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Min, Med, Max);
    }

    /// <summary>
    /// Chooses the dose by comparing the soil result with the references. Without a result, the dose is the minimum.
    /// </summary>
    public int DoseFor(double? result, double mediumReference, double maximumReference)
    => result > maximumReference ? Max
        : result > mediumReference ? Med
        : Min;
}
