using System.Data;
using System.Text.Json;
using Dapper;
using Laboratoire.Application.Mapper;
using Laboratoire.Domain.Entity;
using Laboratoire.Domain.RepositoryContracts;
using Laboratoire.Infrastructure.DbContext;

namespace Laboratoire.Infrastructure.Repository;

/// <summary>
/// Saves a report type and its parameters in one statement, so that neither is left without the other.
/// </summary>
public sealed class AnalysisTypeRepository(DataContext dapper) : IAnalysisTypeRepository
{
    #region SQL queries
    private const string ParameterRows =
    $"""
    SELECT * FROM jsonb_to_recordset(@ParametersParameter::JSONB) AS input(
        "{nameof(Parameter.ParameterId)}" INT,
        "{nameof(Parameter.ParameterName)}" TEXT,
        "{nameof(Parameter.Unit)}" TEXT,
        "{nameof(Parameter.InputQuantity)}" INT,
        "{nameof(Parameter.OfficialDoc)}" TEXT,
        "{nameof(Parameter.Vmp)}" TEXT,
        "{nameof(Parameter.Equation)}" TEXT
    )
    """;
    private const string InsertParameters =
    $"""
    INSERT INTO parameters.parameter(
        catalog_id, parameter_name, unit, input_quantity, official_doc, vmp, equation
    )
    SELECT
        saved_catalog.catalog_id,
        input_row."{nameof(Parameter.ParameterName)}",
        input_row."{nameof(Parameter.Unit)}",
        input_row."{nameof(Parameter.InputQuantity)}",
        input_row."{nameof(Parameter.OfficialDoc)}",
        input_row."{nameof(Parameter.Vmp)}",
        input_row."{nameof(Parameter.Equation)}"
    FROM
        saved_catalog
        CROSS JOIN input_row
    WHERE
        input_row."{nameof(Parameter.ParameterId)}" IS NULL
    """;
    private readonly string _addSql =
    $"""
    WITH input_row AS ({ParameterRows}),
    saved_catalog AS (
        INSERT INTO parameters.catalog(report_type, sample_type, label_name, legends, price)
        VALUES(
            @ReportTypeParameter,
            @SampleTypeParameter,
            @LabelNameParameter,
            @LegendsParameter::JSONB[],
            @PriceParameter
        )
        RETURNING catalog_id
    ),
    added AS ({InsertParameters})
    SELECT catalog_id FROM saved_catalog;
    """;
    private readonly string _updateSql =
    $"""
    WITH input_row AS ({ParameterRows}),
    saved_catalog AS (
        UPDATE parameters.catalog
        SET
            report_type = @ReportTypeParameter,
            sample_type = @SampleTypeParameter,
            label_name = @LabelNameParameter,
            legends = @LegendsParameter::JSONB[],
            price = @PriceParameter
        WHERE
            catalog_id = @CatalogIdParameter
        RETURNING catalog_id
    ),
    removed AS (
        DELETE FROM parameters.parameter AS saved
        WHERE
            saved.catalog_id = @CatalogIdParameter
            AND NOT EXISTS (
                SELECT 1 FROM input_row WHERE input_row."{nameof(Parameter.ParameterId)}" = saved.parameter_id
            )
    ),
    updated AS (
        UPDATE parameters.parameter AS saved
        SET
            parameter_name = input_row."{nameof(Parameter.ParameterName)}",
            unit = input_row."{nameof(Parameter.Unit)}",
            input_quantity = input_row."{nameof(Parameter.InputQuantity)}",
            official_doc = input_row."{nameof(Parameter.OfficialDoc)}",
            vmp = input_row."{nameof(Parameter.Vmp)}",
            equation = input_row."{nameof(Parameter.Equation)}"
        FROM
            input_row
        WHERE
            saved.catalog_id = @CatalogIdParameter
            AND saved.parameter_id = input_row."{nameof(Parameter.ParameterId)}"
    ),
    added AS ({InsertParameters})
    SELECT catalog_id FROM saved_catalog;
    """;
    private readonly string _hasResultsSql =
    """
    SELECT EXISTS(
        SELECT 1
        FROM
            document.protocol
        INNER JOIN
            document.report
            USING (report_id)
        WHERE
            catalog_id = @CatalogIdParameter
            AND CARDINALITY(results) > 0
    );
    """;
    #endregion

    public async Task<bool> AddAsync(AnalysisType analysisType)
    => await dapper.LoadDataSingleAsync<int?>(_addSql, ToParameters(analysisType)) is not null;

    public async Task<bool> UpdateAsync(AnalysisType analysisType)
    => await dapper.LoadDataSingleAsync<int?>(_updateSql, ToParameters(analysisType)) is not null;

    public Task<bool> HasResultsAsync(int? catalogId)
    {
        DynamicParameters parameters = new();
        parameters.Add("@CatalogIdParameter", catalogId, DbType.Int32);
        return dapper.LoadDataSingleAsync<bool>(_hasResultsSql, parameters);
    }

    private static DynamicParameters ToParameters(AnalysisType analysisType)
    {
        var catalog = analysisType.Catalog.ToDb();
        DynamicParameters parameters = new();
        parameters.Add("@CatalogIdParameter", catalog.CatalogId, DbType.Int32);
        parameters.Add("@ReportTypeParameter", catalog.ReportType, DbType.String);
        parameters.Add("@SampleTypeParameter", catalog.SampleType, DbType.String);
        parameters.Add("@LabelNameParameter", catalog.LabelName, DbType.String);
        parameters.Add("@LegendsParameter", catalog.Legends, DbType.Object);
        parameters.Add("@PriceParameter", catalog.Price, DbType.Decimal);
        parameters.Add("@ParametersParameter", JsonSerializer.Serialize(analysisType.Parameters), DbType.String);
        return parameters;
    }
}
