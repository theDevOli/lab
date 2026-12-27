using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Laboratoire.Application.IUtils;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Laboratoire.Application.Utils;

public class Token(IConfiguration config):IToken
{
    // private readonly IConfiguration _config = config;
    private readonly SymmetricSecurityKey _tokenKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
            config.GetSection("Appsettings:TokenKey").Value!)
        );
    public string CreateToken(Guid? userId, string? role)
    {
        Claim[] claims = new Claim[]{
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()!),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim("userId",userId.ToString()!),
            new Claim("role",role!)
        };

        // SymmetricSecurityKey tokenKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(
        //     config.GetSection("Appsettings:TokenKey").Value!)
        // );

        SigningCredentials credentials = new SigningCredentials(
            _tokenKey,
            SecurityAlgorithms.HmacSha512Signature
        );

        SecurityTokenDescriptor descriptor = new SecurityTokenDescriptor()
        {
            Subject = new ClaimsIdentity(claims),
            SigningCredentials = credentials,
            Expires = DateTime.UtcNow.AddMinutes(Constants.TOKEN_DURATION)
        };

        JwtSecurityTokenHandler tokenHandler = new JwtSecurityTokenHandler();

        SecurityToken token = tokenHandler.CreateToken(descriptor);

        return tokenHandler.WriteToken(token);
    }

    public bool ValidateToken(string token)
    => GetPrincipal(token) is not null;

    public Guid? GetValidatedUserId(string token)
    => Guid.TryParse(GetPrincipal(token)?.FindFirst("userId")?.Value, out var userId) ? userId : null;

    private ClaimsPrincipal? GetPrincipal(string token)
    {
        try
        {
            return new JwtSecurityTokenHandler().ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = _tokenKey,
                ValidateIssuer = false,
                ValidateAudience = false,
                ClockSkew = TimeSpan.Zero
            }, out _);
        }
        catch
        {
            return null;
        }
    }

}
