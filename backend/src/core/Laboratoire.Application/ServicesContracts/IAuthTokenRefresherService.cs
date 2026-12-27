using Laboratoire.Application.DTO;

namespace Laboratoire.Application.ServicesContracts;

public interface IAuthTokenRefresherService
{
    Task<string?> RefreshTokenAsync(AuthDtoRefreshToken authDto);
}
