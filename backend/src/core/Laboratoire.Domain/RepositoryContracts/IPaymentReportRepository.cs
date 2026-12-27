using Laboratoire.Domain.Entity;

namespace Laboratoire.Domain.RepositoryContracts;

public interface IPaymentReportRepository
{
    Task<IEnumerable<PaymentEntry>> GetEntriesAsync(int? year, Guid? partnerId);
    Task<IEnumerable<int>> GetYearsAsync(Guid? partnerId);
}
