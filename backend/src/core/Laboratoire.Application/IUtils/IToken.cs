namespace Laboratoire.Application.IUtils;

public interface IToken
{
    string CreateToken(Guid? userId, string? role);
    bool ValidateToken(string token);

    /// <summary>
    /// Returns the user of a token issued by this API, or null when the
    /// signature, the expiration or the user identifier is not valid.
    /// </summary>
    Guid? GetValidatedUserId(string token);
}
