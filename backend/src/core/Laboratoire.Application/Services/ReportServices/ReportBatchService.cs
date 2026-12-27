using Laboratoire.Application.ServicesContracts;
using Laboratoire.Application.Utils;
using Laboratoire.Domain.Entity;
using Laboratoire.Domain.RepositoryContracts;
using Microsoft.Extensions.Logging;

namespace Laboratoire.Application.Services.ReportServices;

/// <summary>
/// Saves the results of many protocols at once: either all of them or none.
/// </summary>
public class ReportBatchService
(
    IProtocolRepository protocolRepository,
    IParameterRepository parameterRepository,
    IReportRepository reportRepository,
    ILogger<ReportBatchService> logger
)
: IReportBatchService
{
    public async Task<Error> SaveResultsAsync(ProtocolResults[] batch)
    {
        if (batch.Length == 0)
            return Error.SetError("Nenhum resultado foi enviado.", 400);

        var protocols = (await protocolRepository.GetAllProtocolsAsync()).ToLookup(protocol => protocol.ProtocolId);
        var parameters = (await parameterRepository.GetAllParametersAsync()).ToLookup(parameter => parameter.CatalogId);
        var reports = new Dictionary<string, Report>();
        var created = new HashSet<Guid?>();

        foreach (var item in batch)
        {
            var found = protocols[item.ProtocolId].ToArray();
            if (found.Length != 1)
                return Refuse(found.Length == 0
                    ? $"{item.ProtocolId}: protocolo não encontrado."
                    : $"{item.ProtocolId}: há mais de um protocolo com este número.");

            var typeParameters = parameters[found[0].CatalogId].ToArray();
            var problem = item.FindProblem(typeParameters);
            if (problem is not null)
                return Refuse(problem);

            var report = new Report { ReportId = found[0].ReportId ?? Guid.NewGuid(), Results = item.Results };
            report.AddEquations(typeParameters);
            if (!reports.TryAdd(item.ProtocolId!, report))
                return Refuse($"{item.ProtocolId}: o protocolo está repetido.");
            if (found[0].ReportId is null)
                created.Add(report.ReportId);
        }

        if (!await reportRepository.SaveBatchAsync(reports, created))
        {
            logger.LogError("Failed to save the results of {Count} protocols", batch.Length);
            return Error.SetError(ErrorMessage.DbError, 500);
        }

        logger.LogInformation("Results of {Count} protocols saved", batch.Length);
        return Error.SetSuccess();
    }

    private Error Refuse(string problem)
    {
        logger.LogWarning("Batch of results refused: {Problem}", problem);
        return Error.SetError(problem, 400);
    }
}
