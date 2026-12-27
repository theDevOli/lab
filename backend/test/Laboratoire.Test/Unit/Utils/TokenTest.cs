using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Laboratoire.Application.Utils;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Laboratoire.Test.Unit.Utils;

public class TokenTest
{
    private static readonly string Key = new('k', 64);
    private static readonly string OtherKey = new('x', 64);

    private readonly Guid _userId = Guid.NewGuid();
    private readonly Token _token = new(new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?> { { "AppSettings:TokenKey", Key } })
        .Build());

    [Fact]
    public void GetValidatedUserId_ShouldReturnUserId_WhenTokenWasIssuedByTheApi()
    => Assert.Equal(_userId, _token.GetValidatedUserId(_token.CreateToken(_userId, "cliente")));

    [Fact]
    public void GetValidatedUserId_ShouldReturnNull_WhenTokenHasNoSignature()
    => AssertRejected(Write(null, DateTime.UtcNow.AddHours(1)));

    [Fact]
    public void GetValidatedUserId_ShouldReturnNull_WhenTokenIsSignedWithAnotherKey()
    => AssertRejected(Write(OtherKey, DateTime.UtcNow.AddHours(1)));

    [Fact]
    public void GetValidatedUserId_ShouldReturnNull_WhenTokenIsExpired()
    => AssertRejected(Write(Key, DateTime.UtcNow.AddMinutes(-1)));

    [Fact]
    public void GetValidatedUserId_ShouldReturnNull_WhenPayloadWasChanged()
    {
        var original = _token.CreateToken(_userId, "cliente").Split('.');
        var forged = Write(null, DateTime.UtcNow.AddHours(1)).Split('.');

        AssertRejected($"{original[0]}.{forged[1]}.{original[2]}");
    }

    [Fact]
    public void GetValidatedUserId_ShouldReturnNull_WhenTokenIsNotAJwt()
    => AssertRejected("not-a-token");

    private void AssertRejected(string token)
    {
        Assert.Null(_token.GetValidatedUserId(token));
        Assert.False(_token.ValidateToken(token));
    }

    private string Write(string? key, DateTime expires)
    {
        var credentials = key is null
            ? null
            : new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha512Signature);

        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            claims: [new Claim("userId", _userId.ToString()), new Claim("role", "admin")],
            notBefore: DateTime.UtcNow.AddHours(-1),
            expires: expires,
            signingCredentials: credentials
        ));
    }
}
