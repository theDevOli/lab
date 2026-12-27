using Laboratoire.Application.DTO;

namespace Laboratoire.Application.ServicesContracts;

public interface IProtocolGetterToDisplayService
{
    Task<IEnumerable<ProtocolDtoList>> GetProtocolListAsync(int year, Guid? id = null, bool isPartner = false);
    Task<ProtocolDtoDisplay?> GetDisplayProtocolAsync(string protocolId);
}
