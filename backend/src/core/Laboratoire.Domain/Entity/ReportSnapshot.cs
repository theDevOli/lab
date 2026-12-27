namespace Laboratoire.Domain.Entity;

/// <summary>
/// Everything that an issued report prints. Later changes to the registers do not reach it.
/// </summary>
public class ReportSnapshot
{
    public ReportPDF Report { get; set; } = new();
    public Parameter[] Parameters { get; set; } = [];

    // A cópia feita pelo script do banco não tem o que o sistema calcula.
    public bool IsComplete()
    => Report.Outputs is not null && (Report.CropIds.Length == 0 || Report.Suggestions is not null);

    // Os valores calculados também são guardados, para uma fórmula nova não mudar o laudo.
    public ReportPDF Print()
    {
        Report.Outputs ??= TableOutput.Parse(Report.Results, Parameters).ToArray();
        return Report;
    }
}
