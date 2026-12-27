using Laboratoire.Domain.RepositoryContracts;
using Laboratoire.Domain.Entity;
using Laboratoire.Application.ServicesContracts;
using Laboratoire.Application.Utils;
using Microsoft.Extensions.Logging;

namespace Laboratoire.Application.Services.ReportServices;

public class ReportGetterPDFService
(
    IReportRepository reportRepository,
    IParameterRepository parameterRepository,
    ICropsNormalizationGetterByReportIdService cropsNormalizationGetter,
    ICropRepository cropRepository,
    IFertilizerRepository fertilizerRepository,
    ILogger<ReportGetterPDFService> logger
)
: IReportGetterPDFService
{

    // Uma mudança feita fora do sistema é registrada aqui, sem o nome de quem a fez.
    public Task<ReportPDF?> GetReportPDFAsync(Guid? reportId)
    => RectifyAsync(reportId, null);

    public async Task<ReportPDF?> RectifyAsync(Guid? reportId, Guid? userId)
    {
        logger.LogInformation("Starting to fetch PDF report for report ID: {ReportId}", reportId);

        var reportPdfTask = reportRepository.GetReportPDFAsync(reportId);
        var parametersTask = parameterRepository.GetParametersByReportIdAsync(reportId);
        var cropsNormalizationTask = cropsNormalizationGetter.GetCropByReportIdAsync(reportId);

        await Task.WhenAll(reportPdfTask, parametersTask, cropsNormalizationTask);

        var reportPdf = await reportPdfTask;
        var parameters = await parametersTask;
        var cropsNormalization = await cropsNormalizationTask;

        if (reportPdf is null || parameters is null)
        {
            logger.LogWarning("Report PDF or parameters not found for report ID: {ReportId}", reportId);
            return null;
        }

        // Fora do prazo de correção, o laudo sai como foi emitido, mesmo que o cadastro mude.
        if (reportPdf.Snapshot is not null && EditPeriod.IsClosed(reportPdf.ProtocolId, BrazilClock.Today))
        {
            var isComplete = reportPdf.Snapshot.IsComplete();
            var issued = reportPdf.Snapshot.Print();
            issued.Rectifications = reportPdf.Rectifications;
            if (!isComplete)
            {
                await SuggestFertilizersAsync(issued, issued.CropIds);
                await reportRepository.RectifyReportAsync(
                    reportId, reportPdf.Snapshot, null, null, issued.Rectifications.Length);
            }
            return issued;
        }

        logger.LogInformation("Parsing outputs for report ID: {ReportId}", reportId);
        reportPdf.FillOutputs(parameters);

        if (cropsNormalization?.Any() is true)
        {
            reportPdf.CropIds = cropsNormalization.Select(link => link.CropId).ToArray();
            reportPdf.Recommendations = cropsNormalization.Select(link => link.Recommendation).OfType<CropRecommendation>().ToArray();
            await SuggestFertilizersAsync(reportPdf, reportPdf.CropIds);
            reportPdf.CropNames = reportPdf.Suggestions!.Select(suggestion => suggestion.CropName).ToArray();
        }

        await KeepIssuedCopyAsync(reportId, reportPdf, userId);

        logger.LogInformation("Completed fetching PDF report for report ID: {ReportId}", reportId);
        return reportPdf;
    }

    private async Task SuggestFertilizersAsync(ReportPDF report, int?[] cropIds)
    {
        if (cropIds.Length == 0)
            return;

        logger.LogInformation("Calculating the fertilizer suggestions of protocol {ProtocolId}", report.ProtocolId);
        var cropsTask = cropRepository.GetAllCropsAsync();
        var fertilizersTask = fertilizerRepository.GetAllFertilizersAsync();
        await Task.WhenAll(cropsTask, fertilizersTask);

        var crops = await cropsTask;
        report.SuggestFertilizers(cropIds.Select(id => crops.First(crop => crop.CropId == id)), await fertilizersTask);
    }

    private async Task KeepIssuedCopyAsync(Guid? reportId, ReportPDF report, Guid? userId)
    {
        if (report.CanIssue(BrazilClock.Today))
        {
            if (!await reportRepository.FreezeReportAsync(reportId, report.ToSnapshot()))
                logger.LogWarning("Report {ReportId} was already issued by another request", reportId);
            return;
        }

        if (report.Snapshot is null || !report.HasResults())
            return;

        var isComplete = report.Snapshot.IsComplete();
        var changes = report.FindChanges();
        if (changes.Length == 0 && isComplete)
            return;

        var rectification = changes.Length == 0
            ? null
            : new Rectification() { Date = BrazilClock.Now, Changes = changes };
        var isSaved = await reportRepository.RectifyReportAsync(
            reportId, report.ToSnapshot(), rectification, userId, report.Rectifications.Length);
        if (!isSaved)
            logger.LogWarning("Report {ReportId} was rectified by another request", reportId);

        if (rectification is not null)
            report.Rectifications = [.. report.Rectifications, rectification];
    }
}
