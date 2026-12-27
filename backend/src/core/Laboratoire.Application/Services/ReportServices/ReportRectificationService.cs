using Laboratoire.Application.DTO;
using Laboratoire.Application.Mapper;
using Laboratoire.Application.ServicesContracts;
using Laboratoire.Application.Utils;
using Laboratoire.Domain.Entity;
using Laboratoire.Domain.RepositoryContracts;
using Microsoft.Extensions.Logging;

namespace Laboratoire.Application.Services.ReportServices;

public class ReportRectificationService
(
    IProtocolRepository protocolRepository,
    IReportRepository reportRepository,
    ICropsNormalizationRepository cropsNormalizationRepository,
    IReportGetterPDFService reportGetterPDFService,
    ILogger<ReportRectificationService> logger
)
: IReportRectificationService
{
    public Error CheckPeriod(IEnumerable<string?> protocolIds)
    {
        var closed = protocolIds.FirstOrDefault(id => EditPeriod.IsClosed(id, BrazilClock.Today));
        if (closed is null)
            return Error.SetSuccess();

        logger.LogWarning("Change refused: protocol {ProtocolId} is too old", closed);
        return Error.SetError(ErrorMessage.EditPeriodClosed(closed, EditPeriod.FirstYear(BrazilClock.Today)), 400);
    }

    public async Task<Error> CheckPeriodAsync(Guid? reportId)
    => CheckPeriod([(await reportRepository.GetReportPDFAsync(reportId))?.ProtocolId]);

    public async Task<Error> CheckPeriodAsync(ProtocolDtoUpdate dto)
    {
        var error = CheckPeriod([dto.ProtocolId]);
        if (!error.IsNotSuccess())
            return error;

        var current = await protocolRepository.GetProtocolByProtocolIdAsync(dto.ProtocolId);
        if (current is null)
            return Error.SetSuccess();

        var report = await reportRepository.GetReportByIdAsync(current.ReportId);
        var crops = await cropsNormalizationRepository.GetCropByReportIdAsync(current.ReportId);
        var isSame = current.HasSameReportData(dto.ToProtocol())
            && dto.ReportId == current.ReportId
            && ReportResult.AreSame(report?.Results, dto.Results)
            // Sem laudo não há de onde ler as culturas, e nada foi impresso com elas.
            && (current.ReportId is null
                || ((crops ?? []).Select(crop => crop.CropId).ToHashSet().SetEquals(dto.Crops ?? [])
                    && CropRecommendation.AreSame(
                        crops?.Select(crop => crop.Recommendation).OfType<CropRecommendation>(), dto.Recommendations)));

        return isSame ? Error.SetSuccess() : error;
    }

    public async Task RecordAsync(IssuedReportFilter filter, Guid? userId)
    {
        // A mudança já foi salva. Se o registro falhar aqui, o próximo PDF o faz, sem o nome.
        try
        {
            var ids = await reportRepository.GetIssuedReportIdsAsync(filter, EditPeriod.FirstYear(BrazilClock.Today));
            foreach (var id in ids)
                await reportGetterPDFService.RectifyAsync(id, userId);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to record the rectifications made by {UserId}", userId);
        }
    }

    public Task<IEnumerable<Rectification>> GetRectificationsAsync(Guid reportId)
    => reportRepository.GetRectificationsAsync(reportId);
}
