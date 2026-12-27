using Laboratoire.Domain.RepositoryContracts;
using Laboratoire.Domain.Entity;
using Laboratoire.Application.ServicesContracts;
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

    public async Task<ReportPDF?> GetReportPDFAsync(Guid? reportId)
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

        logger.LogInformation("Parsing outputs for report ID: {ReportId}", reportId);
 
        reportPdf!.Outputs = TableOutput.Parse(reportPdf.Results, parameters);

        if (cropsNormalization?.Count() > 0)
        {
            logger.LogInformation("Fetching crops and fertilizers for report ID: {ReportId}", reportId);

            var cropsTask = cropRepository.GetAllCropsAsync();
            var fertilizersTask = fertilizerRepository.GetAllFertilizersAsync();

            await Task.WhenAll(cropsTask, fertilizersTask);

            var crops = await cropsTask;
            var fertilizers = await fertilizersTask;
            var reportCrops = cropsNormalization.Select(link => crops.First(crop => crop.CropId == link.CropId));
            logger.LogInformation("Calculating fertilizer suggestions for report ID: {ReportId}", reportId);
            reportPdf.SuggestFertilizers(reportCrops, fertilizers);
        }

        logger.LogInformation("Completed fetching PDF report for report ID: {ReportId}", reportId);
        return reportPdf;
    }
}
