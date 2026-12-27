using Laboratoire.Domain.RepositoryContracts;
using Laboratoire.Domain.Entity;
using Laboratoire.Application.ServicesContracts;
using Laboratoire.Application.DTO;
using Laboratoire.Application.Utils;
using Laboratoire.Application.Mapper;
using Microsoft.Extensions.Logging;

namespace Laboratoire.Application.Services.ChemicalServices;

public class ChemicalAdderService
(
    IChemicalRepository chemicalRepository,
    IChemicalsNormalizationAdderService chemicalsNormalizationAdderService,
    ILogger<ChemicalAdderService> logger
)
: IChemicalAdderService
{

    public async Task<Error> AddChemicalAsync(ChemicalDtoAdd chemicalDto)
    {
        logger.LogInformation("Starting chemical addition process for: {ChemicalName}, {Concentration}",
    chemicalDto.ChemicalName, chemicalDto.Concentration);

        // Conferido antes de gravar, para o reagente não ficar salvo pela metade.
        if (chemicalDto.Hazards?.Contains(null) is true)
        {
            logger.LogWarning("Null hazard ID received for chemical: {ChemicalName}", chemicalDto.ChemicalName);
            return Error.SetError(ErrorMessage.BadRequestIdNotNull, 400);
        }

        var chemical = chemicalDto.ToChemical();

        var exists = await chemicalRepository.DoesChemicalExistByNameAndConcentrationAsync(chemical);
        if (exists)
        {
            logger.LogWarning("Chemical already exists: {ChemicalName}, {Concentration}",
            chemical.ChemicalName, chemical.Concentration);
            return Error.SetError(ErrorMessage.ConflictPost, 409);
        }

        var chemicalId = await chemicalRepository.AddChemicalAsync(chemical);
        if (chemicalId is null)
        {
            logger.LogError("Failed to insert chemical into database: {ChemicalName}, {Concentration}",
        chemical.ChemicalName, chemical.Concentration);
            return Error.SetError(ErrorMessage.DbError, 500);
        }

        chemical.ChemicalId = chemicalId;
        var hazards = chemical.LinkHazards(chemicalDto.Hazards);
        if (hazards is null or [])
        {
            logger.LogInformation("Chemical ID {ChemicalId} added without hazards.", chemicalId);
            return Error.SetSuccess();
        }
        return await chemicalsNormalizationAdderService.AddHazardAsync(hazards);

    }

}
