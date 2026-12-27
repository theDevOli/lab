using System.Data;
using Dapper;

using Laboratoire.Domain.Entity;
using Laboratoire.Domain.RepositoryContracts;
using Laboratoire.Infrastructure.DbContext;

namespace Laboratoire.Infrastructure.Repository;

public sealed class PaymentReportRepository(DataContext dapper) : IPaymentReportRepository
{
    #region SQL queries
    // Uma entrada do caixa pode pagar vários protocolos. Ela quita do mais antigo
    // ao mais novo, e o último fica com o que sobrar.
    private readonly string _getEntriesSql =
    $"""
    WITH charge AS (
        SELECT
            p.protocol_id,
            p.partner_id,
            p.client_id,
            p.entry_date,
            p.price,
            cf.payment_date,
            COALESCE(cf.total_paid, 0) - (SUM(p.price) OVER oldest_first - p.price) AS available,
            LEAD(p.protocol_id) OVER oldest_first IS NULL AS is_last
        FROM
            document.protocol AS p
        LEFT JOIN
            cash_flow.cash_flow AS cf
            ON cf.cash_flow_id = p.cash_flow_id
        WINDOW oldest_first AS (PARTITION BY COALESCE(p.cash_flow_id::TEXT, p.protocol_id) ORDER BY p.entry_date, p.protocol_id)
    )
    SELECT
        c.protocol_id AS {nameof(PaymentEntry.ProtocolId)},
        c.partner_id AS {nameof(PaymentEntry.PartnerId)},
        partner.partner_name AS {nameof(PaymentEntry.PartnerName)},
        client.client_name AS {nameof(PaymentEntry.ClientName)},
        c.entry_date AS {nameof(PaymentEntry.EntryDate)},
        c.payment_date AS {nameof(PaymentEntry.PaymentDate)},
        c.price AS {nameof(PaymentEntry.Price)},
        GREATEST(CASE WHEN c.is_last THEN c.available ELSE LEAST(c.available, c.price) END, 0) AS {nameof(PaymentEntry.Paid)}
    FROM
        charge AS c
    INNER JOIN
        customers.partner AS partner USING (partner_id)
    INNER JOIN
        customers.client AS client USING (client_id)
    WHERE
        (@YearParameter IS NULL OR EXTRACT(YEAR FROM c.entry_date) = @YearParameter)
        AND (@PartnerIdParameter IS NULL OR c.partner_id = @PartnerIdParameter);
    """;
    private readonly string _getYearsSql =
    """
    SELECT DISTINCT
        EXTRACT(YEAR FROM entry_date)::INT AS year
    FROM
        document.protocol
    WHERE
        partner_id IS NOT NULL
        AND (@PartnerIdParameter IS NULL OR partner_id = @PartnerIdParameter)
    ORDER BY
        year DESC;
    """;
    #endregion

    public Task<IEnumerable<PaymentEntry>> GetEntriesAsync(int? year, Guid? partnerId)
    {
        DynamicParameters parameters = new();
        parameters.Add("@YearParameter", year, DbType.Int32);
        parameters.Add("@PartnerIdParameter", partnerId, DbType.Guid);

        return dapper.LoadDataAsync<PaymentEntry>(_getEntriesSql, parameters);
    }

    public Task<IEnumerable<int>> GetYearsAsync(Guid? partnerId)
    {
        DynamicParameters parameters = new();
        parameters.Add("@PartnerIdParameter", partnerId, DbType.Guid);

        return dapper.LoadDataAsync<int>(_getYearsSql, parameters);
    }
}
