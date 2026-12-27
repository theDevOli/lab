using System.Data;
using System.Text.Json;
using Dapper;

using Laboratoire.Infrastructure.DbContext;
using Laboratoire.Domain.Entity;
using Laboratoire.Domain.RepositoryContracts;

namespace Laboratoire.Infrastructure.Repository;

public sealed class CropsNormalizationRepository(DataContext dapper) : ICropsNormalizationRepository
{
#region SQL queries
    private readonly string _addCropsSql =
    """
    INSERT INTO document.crop_protocol(crop_id, protocol_id, recommendation)
    SELECT
        crop_id,
        protocol_id,
        recommendation
    FROM
        jsonb_to_recordset(@LinksParameter::JSONB) AS link(
            crop_id INT,
            protocol_id TEXT,
            recommendation JSONB
        );
    """;
    private readonly string _deleteCropSql =
    $"""
    DELETE FROM 
        document.crop_protocol
    WHERE 
        protocol_id = @ProtocolIdParameter;
    """;
    private readonly string _getAllCropsSql =
    $"""
    SELECT
        crop_id AS {nameof(CropsNormalization.CropId)},
        protocol_id AS {nameof(CropsNormalization.ProtocolId)},
        recommendation AS {nameof(CropsNormalization.Recommendation)}
    FROM 
        document.crop_protocol;
    """;
    private readonly string _getCropsByReportIdSql =
    $"""
    SELECT
        cp.crop_id AS {nameof(CropsNormalization.CropId)},
        cp.protocol_id AS {nameof(CropsNormalization.ProtocolId)},
        cp.recommendation AS {nameof(CropsNormalization.Recommendation)}
    FROM 
        document.crop_protocol AS cp
    INNER JOIN 
        document.protocol AS dp
        ON cp.protocol_id = dp.protocol_id
    WHERE 
        report_id = @ReportIdParameter;
    """;
    private readonly string _getCropsByProtocolIdSql =
    $"""
    SELECT
        crop_id AS {nameof(CropsNormalization.CropId)},
        protocol_id AS {nameof(CropsNormalization.ProtocolId)},
        recommendation AS {nameof(CropsNormalization.Recommendation)}
    FROM 
        document.crop_protocol
    WHERE 
        protocol_id = @ProtocolIdParameter;
    """;
    private readonly string _countCropSql =
    $"""
    SELECT
            COUNT(protocol_id)
        FROM 
            document.crop_protocol
        WHERE 
            protocol_id = @ProtocolIdParameter;
    """;
    #endregion
    public async Task<bool> AddCropsAsync(IEnumerable<CropsNormalization> cropsNormalization)
    {
        var links = cropsNormalization.Select(link => new
        {
            crop_id = link.CropId,
            protocol_id = link.ProtocolId,
            recommendation = link.Recommendation
        });
        DynamicParameters parameters = new();
        parameters.Add("@LinksParameter", JsonSerializer.Serialize(links), DbType.String);

        return await dapper.ExecuteSqlAsync(_addCropsSql, parameters);
    }
    public async Task<bool> IsThereNoneCropsAsync(string? protocolId)
    {
        DynamicParameters parameters = new DynamicParameters();
        parameters.Add("@ProtocolIdParameter", protocolId, DbType.String);

        return await dapper.LoadDataSingleAsync<int>(_countCropSql, parameters) == 0;
    }
    public async Task<bool> DeleteCropsAsync(string? protocolId)
    {
        DynamicParameters parameters = new DynamicParameters();
        parameters.Add("@ProtocolIdParameter", protocolId, DbType.String);

        return await dapper.ExecuteSqlAsync(_deleteCropSql, parameters);
    }
    public async Task<IEnumerable<CropsNormalization>> GetAllCropsAsync()
    => (await dapper.LoadDataAsync<Row>(_getAllCropsSql)).Select(row => row.ToEntity()).ToList();
    public async Task<IEnumerable<CropsNormalization>?> GetCropByReportIdAsync(Guid? reportId)
    {
        DynamicParameters parameters = new DynamicParameters();
        parameters.Add("@ReportIdParameter", reportId, DbType.Guid);

        return (await dapper.LoadDataAsync<Row>(_getCropsByReportIdSql, parameters)).Select(row => row.ToEntity()).ToList();
    }
    public async Task<IEnumerable<CropsNormalization>> GetCropsByProtocolIdAsync(string protocolId)
    {
        DynamicParameters parameters = new DynamicParameters();
        parameters.Add("@ProtocolIdParameter", protocolId, DbType.String);

        return (await dapper.LoadDataAsync<Row>(_getCropsByProtocolIdSql, parameters)).Select(row => row.ToEntity()).ToList();
    }

    private sealed class Row
    {
        public int? CropId { get; set; }
        public string? ProtocolId { get; set; }
        public string? Recommendation { get; set; }

        public CropsNormalization ToEntity()
        => new()
        {
            CropId = CropId,
            ProtocolId = ProtocolId,
            Recommendation = Recommendation is null ? null : JsonSerializer.Deserialize<CropRecommendation>(Recommendation)
        };
    }
}
