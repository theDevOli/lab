using System.Security.Claims;

namespace Laboratoire.UI.Utils;

public static class UserExtensions
{
    public static Guid? GetUserId(this ClaimsPrincipal? user)
    => Guid.TryParse(user?.FindFirst("userId")?.Value, out var userId) ? userId : null;
}
