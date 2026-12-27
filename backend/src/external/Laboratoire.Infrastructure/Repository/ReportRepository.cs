using System.Data;
using System.Text.Json;
using Dapper;

using Laboratoire.Infrastructure.DbContext;
using Laboratoire.Application.DTO;
using Laboratoire.Domain.Entity;
using Laboratoire.Domain.RepositoryContracts;
using Laboratoire.Application.Mapper;

namespace Laboratoire.Infrastructure.Repository;

public sealed class ReportRepository(DataContext dapper) : IReportRepository
{
    #region SQL queries
    private readonly string _getAllReports =
    $"""
    SELECT
        report_id AS {nameof(Report.ReportId)},
        results AS {nameof(Report.Results)}
    FROM 
        document.report;
    """;
    private readonly string _getReportById =
    $"""
    SELECT
        report_id AS {nameof(Report.ReportId)},
        results AS {nameof(Report.Results)}
    FROM 
        document.report
    WHERE 
        report_id = @ReportIdParameter;
    """;
    private readonly string _addReportSql =
    $"""
    INSERT INTO document.report 
    (results)
    VALUES 
    (@ResultsParameter ::JSONB[])
    RETURNING 
        report_id;
    """;
    private readonly string _patchReportSql =
    $"""
    UPDATE document.report
    SET
        results = @ResultsParameter ::JSONB[]
    WHERE
        report_id = @ReportIdParameter;
    """;
    private readonly string _getPDFReportSql =
    $"""
    SELECT
        pr.entry_date AS {nameof(Protocol.EntryDate)},
        pr.report_date AS {nameof(Protocol.ReportDate)},
        pr.is_collected_by_client AS {nameof(Protocol.IsCollectedByClient)},
        pr.protocol_id AS {nameof(Protocol.ProtocolId)},

        r.results AS {nameof(Report.Results)},
        r.snapshot AS {nameof(ReportDtoPDFDb.Snapshot)},
        r.rectifications AS {nameof(ReportDtoPDFDb.Rectifications)},

        c.client_name AS {nameof(Client.ClientName)},
        c.client_tax_id AS {nameof(Client.ClientTaxId)},
        c.client_email AS {nameof(Client.ClientEmail)},
        c.client_phone AS {nameof(Client.ClientPhone)},

        p.property_name AS {nameof(Property.PropertyName)},
        p.city AS {nameof(Property.City)},
        p.area AS {nameof(Property.Area)},
        p.ccir AS {nameof(Property.Ccir)},
        p.itr_nirf AS {nameof(Property.ItrNirf)},
        p.registration AS {nameof(Property.Registration)},
        p.cei AS {nameof(Property.Cei)},

        ca.report_type AS {nameof(Catalog.ReportType)},
        ca.sample_type AS {nameof(Catalog.SampleType)},
        ca.label_name AS {nameof(Catalog.LabelName)},
        ca.catalog_id AS {nameof(Catalog.CatalogId)},
        ca.legends AS {nameof(Catalog.Legends)},

        s.state_code AS {nameof(State.StateCode)}
        FROM 
            document.protocol AS pr
        INNER JOIN 
            document.report AS r 
            USING (report_id)
        INNER JOIN 
            customers.client AS c
            USING (client_id)
        INNER JOIN 
            customers.property AS p 
            USING (property_id)
        INNER JOIN 
            parameters.catalog AS ca
            USING(catalog_id)
        INNER JOIN 
            utils.state AS s
            ON p.state_id = s.state_id
        WHERE 
            r.report_id = @ReportIdParameter;
    """;
    // Uma só instrução: ou grava todos os protocolos, ou nenhum.
    private readonly string _saveBatchSql =
    """
    WITH input_row AS (
        SELECT
            protocol_id,
            report_id,
            is_new,
            ARRAY(SELECT jsonb_array_elements(results)) AS results
        FROM
            jsonb_to_recordset(@BatchParameter::JSONB) AS input(
                protocol_id TEXT,
                report_id UUID,
                is_new BOOLEAN,
                results JSONB
            )
    ),
    added AS (
        INSERT INTO document.report(report_id, results)
        SELECT report_id, results FROM input_row WHERE is_new
        RETURNING report_id
    ),
    linked AS (
        UPDATE document.protocol AS protocol
        SET
            report_id = input_row.report_id
        FROM
            input_row
        WHERE
            input_row.is_new
            AND protocol.protocol_id = input_row.protocol_id
            AND protocol.report_id IS NULL
        RETURNING 1
    ),
    updated AS (
        UPDATE document.report AS report
        SET
            results = input_row.results
        FROM
            input_row
        WHERE
            NOT input_row.is_new
            AND report.report_id = input_row.report_id
        RETURNING 1
    )
    SELECT (SELECT COUNT(*) FROM linked) + (SELECT COUNT(*) FROM updated);
    """;
    // Só a primeira emissão grava.
    private readonly string _freezeReportSql =
    """
    UPDATE document.report
    SET
        snapshot = @SnapshotParameter::JSONB
    WHERE
        report_id = @ReportIdParameter
        AND snapshot IS NULL;
    """;
    private readonly string _rectifyReportSql =
    """
    UPDATE document.report
    SET
        snapshot = @SnapshotParameter::JSONB,
        rectifications = CASE
            WHEN @RectificationParameter::JSONB IS NULL THEN rectifications
            ELSE rectifications || jsonb_build_array(
                @RectificationParameter::JSONB || jsonb_build_object(
                    'UserName',
                    (
                        SELECT COALESCE(employee.name, partner.partner_name, account.username)
                        FROM users.user AS account
                        LEFT JOIN employee.employee AS employee USING (user_id)
                        LEFT JOIN customers.partner AS partner ON partner.user_id = account.user_id
                        WHERE account.user_id = @UserIdParameter
                        LIMIT 1
                    )
                )
            )
        END
    WHERE
        report_id = @ReportIdParameter
        AND jsonb_array_length(rectifications) = @CountParameter;
    """;
    private readonly string _getIssuedReportIdsSql =
    """
    SELECT
        r.report_id
    FROM
        document.report AS r
        INNER JOIN document.protocol AS p USING (report_id)
    WHERE
        r.snapshot IS NOT NULL
        AND CARDINALITY(r.results) > 0
        AND RIGHT(p.protocol_id, 4) >= @FirstYearParameter
        AND (
            p.protocol_id = ANY(@ProtocolIdsParameter::TEXT[])
            OR r.report_id = @ReportIdParameter
            OR p.client_id = @ClientIdParameter
            OR p.property_id = @PropertyIdParameter
        );
    """;
    private readonly string _getRectificationsSql =
    """
    SELECT rectifications FROM document.report WHERE report_id = @ReportIdParameter;
    """;
    private readonly string _resetReportSql =
    $"""
    UPDATE document.report
    SET
        results = null
    WHERE 
        report_id = @ReportIdParameter;
    """;

    private readonly string _deleteReportSql =
    $"""
    DELETE FROM document.report
    WHERE
        report_id = @ReportIdParameter;
    """;
    #endregion
    public async Task<Guid?> AddReportAsync(Report report)
    {
        var reportDto = report.ToDb();

        DynamicParameters parameters = new DynamicParameters();
        parameters.Add("@ResultsParameter", reportDto.Results, DbType.Object);

        return await dapper.LoadDataSingleAsync<Guid>(_addReportSql, parameters);
    }

    public Task<bool> DeleteReportAsync(Guid? reportId)
    {
        DynamicParameters parameters = new();
        parameters.Add("@ReportIdParameter", reportId, DbType.Guid);

        return dapper.ExecuteSqlAsync(_deleteReportSql, parameters);
    }

    public async Task<bool> DoesReportExistsAsync(Report report)
    => await GetReportByIdAsync(report.ReportId) is not null;
    public async Task<IEnumerable<Report>> GetAllReportsAsync()
    {
        var reports = await dapper.LoadDataAsync<ReportDtoDb>(_getAllReports);

        return reports.Select(res => res.FromDb());
    }
    public async Task<Report?> GetReportByIdAsync(Guid? reportId)
    {
        DynamicParameters parameters = new DynamicParameters();
        parameters.Add("@ReportIdParameter", reportId, DbType.Guid);

        var report = await dapper.LoadDataSingleAsync<ReportDtoDb>(_getReportById, parameters);

        if (report is null)
            return null;

        return report.FromDb();
    }
    public async Task<ReportPDF?> GetReportPDFAsync(Guid? reportId)
    {
        if (reportId is null)
            return null;
        DynamicParameters parameters = new DynamicParameters();
        parameters.Add("@ReportIdParameter", reportId, DbType.Guid);

        var reportDto = await dapper.LoadDataSingleAsync<ReportDtoPDFDb>(_getPDFReportSql, parameters);
        return reportDto?.FromDb();
    }
    public async Task<bool> PatchReportAsync(Report report)
    {
        var reportDto = report.ToDb();

        DynamicParameters parameters = new DynamicParameters();
        parameters.Add("@ResultsParameter", reportDto.Results, DbType.Object);
        parameters.Add("@ReportIdParameter", reportDto.ReportId, DbType.Guid);

        return await dapper.ExecuteSqlAsync(_patchReportSql, parameters);
    }
    public async Task<bool> SaveBatchAsync(IReadOnlyDictionary<string, Report> reports, ISet<Guid?> created)
    {
        var batch = reports.Select(item => new
        {
            protocol_id = item.Key,
            report_id = item.Value.ReportId,
            is_new = created.Contains(item.Value.ReportId),
            results = item.Value.Results
        });
        DynamicParameters parameters = new();
        parameters.Add("@BatchParameter", JsonSerializer.Serialize(batch), DbType.String);

        return await dapper.LoadDataSingleAsync<long>(_saveBatchSql, parameters) == reports.Count;
    }
    public Task<bool> FreezeReportAsync(Guid? reportId, ReportSnapshot snapshot)
    {
        DynamicParameters parameters = new();
        parameters.Add("@ReportIdParameter", reportId, DbType.Guid);
        parameters.Add("@SnapshotParameter", JsonSerializer.Serialize(snapshot, ReportMapper.SnapshotOptions), DbType.String);

        return dapper.ExecuteSqlAsync(_freezeReportSql, parameters);
    }
    public Task<bool> RectifyReportAsync(Guid? reportId, ReportSnapshot snapshot, Rectification? rectification, Guid? userId, int recordedCount)
    {
        DynamicParameters parameters = new();
        parameters.Add("@ReportIdParameter", reportId, DbType.Guid);
        parameters.Add("@SnapshotParameter", JsonSerializer.Serialize(snapshot, ReportMapper.SnapshotOptions), DbType.String);
        parameters.Add("@RectificationParameter", rectification is null ? null : JsonSerializer.Serialize(rectification), DbType.String);
        parameters.Add("@UserIdParameter", userId, DbType.Guid);
        parameters.Add("@CountParameter", recordedCount, DbType.Int32);

        return dapper.ExecuteSqlAsync(_rectifyReportSql, parameters);
    }
    public Task<IEnumerable<Guid>> GetIssuedReportIdsAsync(IssuedReportFilter filter, int firstYear)
    {
        DynamicParameters parameters = new();
        parameters.Add("@FirstYearParameter", firstYear.ToString(), DbType.String);
        parameters.Add("@ProtocolIdsParameter", filter.ProtocolIds ?? [], DbType.Object);
        parameters.Add("@ReportIdParameter", filter.ReportId, DbType.Guid);
        parameters.Add("@ClientIdParameter", filter.ClientId, DbType.Guid);
        parameters.Add("@PropertyIdParameter", filter.PropertyId, DbType.Int32);

        return dapper.LoadDataAsync<Guid>(_getIssuedReportIdsSql, parameters);
    }
    public async Task<IEnumerable<Rectification>> GetRectificationsAsync(Guid reportId)
    {
        DynamicParameters parameters = new();
        parameters.Add("@ReportIdParameter", reportId, DbType.Guid);

        return (await dapper.LoadDataSingleAsync<string>(_getRectificationsSql, parameters)).ToRectifications();
    }
    public async Task<bool> ResetReportAsync(Guid? reportId)
    {
        DynamicParameters parameters = new DynamicParameters();
        parameters.Add("@ReportIdParameter", reportId, DbType.Guid);

        return await dapper.ExecuteSqlAsync(_resetReportSql, parameters);
    }
}

