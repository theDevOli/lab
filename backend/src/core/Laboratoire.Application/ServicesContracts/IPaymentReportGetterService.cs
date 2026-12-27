using Laboratoire.Domain.Entity;

namespace Laboratoire.Application.ServicesContracts;

public interface IPaymentReportGetterService
{
    /// <param name="onlyPartnerId">The only partner the reader may see, or null for all of them.</param>
    Task<PaymentReport> GetReportAsync(int? year, Guid? partnerId, Guid? onlyPartnerId);
    Task<PaymentReport?> GetPartnerReportAsync(int? year, Guid partnerId);
    Task<Guid?> GetPartnerIdByUserAsync(Guid? userId);
}
