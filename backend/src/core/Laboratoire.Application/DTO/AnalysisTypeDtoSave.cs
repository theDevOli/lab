using System.ComponentModel.DataAnnotations;
using Laboratoire.Domain.Entity;

namespace Laboratoire.Application.DTO;

public sealed class AnalysisTypeDtoSave
{
    [Required]
    [MaxLength(100)]
    public string? LabelName { get; set; }
    [Required]
    [MaxLength(100)]
    public string? ReportType { get; set; }
    [Required]
    [MaxLength(100)]
    public string? SampleType { get; set; }
    [Required]
    [Range(0.0, 999.99)]
    public decimal? Price { get; set; }
    [Required]
    public Legend[]? Legends { get; set; }
    [Required]
    public AnalysisParameterDto[]? Parameters { get; set; }
}

public sealed class AnalysisParameterDto
{
    // Nulo quando o ensaio ainda não foi salvo.
    public int? ParameterId { get; set; }
    [Required]
    [MaxLength(80)]
    public string? ParameterName { get; set; }
    [Required]
    public int? InputQuantity { get; set; }
    [MaxLength(80)]
    public string? Unit { get; set; }
    [MaxLength(80)]
    public string? OfficialDoc { get; set; }
    [MaxLength(80)]
    public string? Vmp { get; set; }
    [MaxLength(80)]
    public string? Equation { get; set; }
}
