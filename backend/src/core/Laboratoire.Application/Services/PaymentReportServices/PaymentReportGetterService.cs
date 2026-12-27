using Laboratoire.Application.ServicesContracts;
using Laboratoire.Application.Utils;
using Laboratoire.Domain.Entity;
using Laboratoire.Domain.RepositoryContracts;
using Microsoft.Extensions.Logging;

namespace Laboratoire.Application.Services.PaymentReportServices;

public class PaymentReportGetterService
(
    IPaymentReportRepository paymentReportRepository,
    IPartnerRepository partnerRepository,
    ILogger<PaymentReportGetterService> logger
)
: IPaymentReportGetterService
{
    public async Task<PaymentReport> GetReportAsync(int? year, Guid? partnerId, Guid? onlyPartnerId)
    {
        logger.LogInformation("Creating the payment report of year {Year} and partner {PartnerId}", year, onlyPartnerId ?? partnerId);
        var entriesTask = paymentReportRepository.GetEntriesAsync(year, onlyPartnerId);
        var yearsTask = paymentReportRepository.GetYearsAsync(onlyPartnerId);
        await Task.WhenAll(entriesTask, yearsTask);

        var report = PaymentReport.Create(await entriesTask, year, onlyPartnerId ?? partnerId, BrazilClock.Today);
        report.Years = (await yearsTask).ToArray();
        return report;
    }

    public async Task<PaymentReport?> GetPartnerReportAsync(int? year, Guid partnerId)
    {
        var partner = await partnerRepository.GetPartnerByIdAsync(partnerId);
        if (partner is null)
        {
            logger.LogWarning("Partner {PartnerId} not found for the payment report", partnerId);
            return null;
        }

        var report = await GetReportAsync(year, partnerId, partnerId);
        report.PartnerName = partner.PartnerName;
        return report;
    }

    public async Task<Guid?> GetPartnerIdByUserAsync(Guid? userId)
    => userId is null
        ? null
        : (await partnerRepository.GetAllPartnersAsync()).FirstOrDefault(partner => partner.UserId == userId)?.PartnerId;
}
