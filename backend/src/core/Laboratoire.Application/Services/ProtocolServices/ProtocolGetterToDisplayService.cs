using Laboratoire.Application.DTO;
using Laboratoire.Application.Mapper;
using Laboratoire.Application.ServicesContracts;
using Laboratoire.Domain.RepositoryContracts;
using Microsoft.Extensions.Logging;

namespace Laboratoire.Application.Services.ProtocolServices;

public class ProtocolGetterToDisplayService
(
    IProtocolRepository protocolRepository,
    ICropsNormalizationRepository cropsNormalizationRepository,
    IPartnerGetterByIdService partnerGetterByIdService,
    ILogger<ProtocolGetterToDisplayService> logger
)
: IProtocolGetterToDisplayService
{
    public async Task<IEnumerable<ProtocolDtoList>> GetProtocolListAsync(int year, Guid? id = null, bool isPartner = false)
    {
        logger.LogInformation("Listing protocols of year {Year}, id {Id}, is partner {IsPartner}", year, id, isPartner);

        if (!isPartner)
            return await protocolRepository.GetProtocolListAsync<ProtocolDtoList>(year, clientId: id);

        // O projetista vê os protocolos de todo o seu escritório.
        var officeId = (await partnerGetterByIdService.GetPartnerByIdAsync(id))?.OfficeId;
        if (officeId is null)
        {
            logger.LogWarning("Partner {Id} has no office, so there are no protocols to list", id);
            return [];
        }

        return await protocolRepository.GetProtocolListAsync<ProtocolDtoList>(year, officeId: officeId);
    }

    public async Task<ProtocolDtoDisplay?> GetDisplayProtocolAsync(string protocolId)
    {
        var protocolTask = protocolRepository.GetDisplayProtocolAsync<ProtocolDtoDisplayDb>(protocolId);
        var cropsTask = cropsNormalizationRepository.GetCropsByProtocolIdAsync(protocolId);
        await Task.WhenAll(protocolTask, cropsTask);

        var protocol = await protocolTask;
        if (protocol is null)
            logger.LogWarning("Protocol {ProtocolId} not found to display", protocolId);

        return protocol?.ToProtocolDisplay(await cropsTask);
    }
}
