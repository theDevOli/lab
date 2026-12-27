using Laboratoire.Application.DTO;
using Laboratoire.Application.IUtils;
using Laboratoire.Application.ServicesContracts;
using Laboratoire.Domain.RepositoryContracts;
using Microsoft.Extensions.Logging;

namespace Laboratoire.Application.Services.AuthServices;

public class AuthTokenRefresherService
(
    ILogger<AuthTokenRefresherService> logger,
    IToken token,
    IUserRepository userRepository,
    IRoleGetterByUserIdService roleGetterByUserIdService
)
: IAuthTokenRefresherService
{
    public async Task<string?> RefreshTokenAsync(AuthDtoRefreshToken authDto)
    {
        logger.LogInformation("Refreshing token is initialized.");
        if (string.IsNullOrEmpty(authDto.RefreshToken))
        {
            logger.LogError("Refresh token is null or empty.");
            return null;
        }

        var userId = token.GetValidatedUserId(authDto.RefreshToken);
        if (userId is null)
        {
            logger.LogWarning("Refresh rejected: the token is not valid.");
            return null;
        }

        var user = await userRepository.GetUserByIdAsync(userId);
        if (user is null || user.IsActive == false)
        {
            logger.LogWarning("Refresh rejected: user {UserId} does not exist or is inactive.", userId);
            return null;
        }

        // The role comes from the database, so a changed role takes effect here.
        var role = await roleGetterByUserIdService.GetRoleNameByUserIdAsync(userId);
        if (role is null)
        {
            logger.LogWarning("Refresh rejected: user {UserId} has no role.", userId);
            return null;
        }

        logger.LogInformation("Refreshing token is successfully completed.");
        return token.CreateToken(userId, role);
    }
}
