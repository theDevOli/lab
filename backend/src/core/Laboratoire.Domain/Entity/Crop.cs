using System.ComponentModel.DataAnnotations;
using Laboratoire.Domain.ObjectValues;

namespace Laboratoire.Domain.Entity;

public class Crop
{
    private const double PhosphorusMediumReference = 10;
    private const double PhosphorusMaximumReference = 20;
    private const double PotassiumMediumReference = 30;
    private const double PotassiumMaximumReference = 60;
    private const double LimingFactor = 1.25;
    private const double KilogramsPerTon = 1000;
    private const string CoverFormulation = "30-00-10";
    private const int CoverNitrogen = 30;

    [Required]
    public int? CropId { get; set; }
    [Required]
    public string? CropName { get; set; }
    public int? NitrogenCover { get; set; }
    [Required]
    public int? NitrogenFoundation { get; set; }
    [Required]
    public CropParameter? Phosphorus { get; set; }
    [Required]
    public CropParameter? Potassium { get; set; }
    [Required]
    public int? MinV { get; set; }
    public string? ExtraData { get; set;}

    public override bool Equals(object? obj)
    {
        if (obj is null || this.GetType() != obj.GetType())
            return false;

        Crop other = (Crop)obj;

        return other.CropId == this.CropId
        && other.CropName == this.CropName;
    }

    public override int GetHashCode()
    => HashCode.Combine(this.CropId, this.CropName);

    public FertilizerSuggestion SuggestFertilizer(SoilAnalysis soil, IEnumerable<Fertilizer> fertilizers, CropRecommendation? informed = null)
    {
        var necessity = GetNecessity(soil);
        var fertilizer = Fertilizer.ChooseFor(necessity, fertilizers);
        var liming = GetLimingInTons(soil);
        var baseQuantity = (double)necessity.Nitrogen! * 100 / fertilizer.Nitrogen!.Value;

        return new FertilizerSuggestion()
        {
            CropName = CropName!,
            CalagemTon = liming,
            CalagemKg = liming * KilogramsPerTon / NPKFormulation.TarefasPerHectare,
            NitrogenNecessity = necessity.Nitrogen,
            PhosphorusNecessity = necessity.Phosphorus,
            PotassiumNecessity = necessity.Potassium,
            Base = NPKFormulation.Create(fertilizer.GetFormulation(), baseQuantity)
                .ReplaceWith(informed?.Base, necessity.Nitrogen),
            Cover = NPKFormulation.Create(CoverFormulation, NitrogenCover * 100 / CoverNitrogen)
                .ReplaceWith(informed?.Cover, NitrogenCover)
        };
    }

    private Npk GetNecessity(SoilAnalysis soil)
    => new(
        NitrogenFoundation,
        Phosphorus?.DoseFor(soil.Phosphorus, PhosphorusMediumReference, PhosphorusMaximumReference),
        Potassium?.DoseFor(soil.Potassium, PotassiumMediumReference, PotassiumMaximumReference));

    // Only a soil below the minimum base saturation of the crop needs liming.
    private double? GetLimingInTons(SoilAnalysis soil)
    => MinV > soil.BaseSaturation
        ? (MinV - soil.BaseSaturation) * soil.Ctc * LimingFactor / 100
        : null;
}
