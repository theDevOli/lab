using Laboratoire.Application.DTO;
using Laboratoire.Application.IUtils;
using Laboratoire.Application.Services.AuthServices;
using Laboratoire.Application.ServicesContracts;
using Laboratoire.Domain.Entity;
using Laboratoire.Domain.RepositoryContracts;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Laboratoire.Test.Unit.Services.AuthServices;

public class AuthTokenRefresherServiceTest
{
    private readonly Guid _userId = Guid.NewGuid();
    private readonly AuthDtoRefreshToken _authDto = new() { RefreshToken = "current.jwt.token" };
    private readonly Mock<IToken> _tokenMock = new();
    private readonly Mock<IUserRepository> _userRepositoryMock = new();
    private readonly Mock<IRoleGetterByUserIdService> _roleGetterMock = new();
    private readonly AuthTokenRefresherService _service;

    public AuthTokenRefresherServiceTest()
    {
        _tokenMock.Setup(t => t.GetValidatedUserId("current.jwt.token")).Returns(_userId);
        _tokenMock.Setup(t => t.CreateToken(_userId, "recepção")).Returns("new.jwt.token");
        _userRepositoryMock.Setup(r => r.GetUserByIdAsync(_userId)).ReturnsAsync(new User { UserId = _userId, IsActive = true });
        _roleGetterMock.Setup(r => r.GetRoleNameByUserIdAsync(_userId)).ReturnsAsync("recepção");

        _service = new AuthTokenRefresherService(
            NullLogger<AuthTokenRefresherService>.Instance,
            _tokenMock.Object,
            _userRepositoryMock.Object,
            _roleGetterMock.Object
        );
    }

    [Fact]
    public async Task RefreshTokenAsync_ShouldReturnNewTokenWithRoleFromDatabase_WhenTokenIsValid()
    {
        var result = await _service.RefreshTokenAsync(_authDto);

        Assert.Equal("new.jwt.token", result);
        _tokenMock.Verify(t => t.CreateToken(_userId, "recepção"), Times.Once);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task RefreshTokenAsync_ShouldReturnNull_WhenTokenIsNullOrEmpty(string? refreshToken)
    => await AssertRejectedAsync(new AuthDtoRefreshToken { RefreshToken = refreshToken });

    [Fact]
    public async Task RefreshTokenAsync_ShouldReturnNull_WhenTokenIsNotValid()
    {
        _tokenMock.Setup(t => t.GetValidatedUserId("current.jwt.token")).Returns((Guid?)null);

        await AssertRejectedAsync(_authDto);
    }

    [Fact]
    public async Task RefreshTokenAsync_ShouldReturnNull_WhenUserDoesNotExist()
    {
        _userRepositoryMock.Setup(r => r.GetUserByIdAsync(_userId)).ReturnsAsync((User?)null);

        await AssertRejectedAsync(_authDto);
    }

    [Fact]
    public async Task RefreshTokenAsync_ShouldReturnNull_WhenUserIsInactive()
    {
        _userRepositoryMock.Setup(r => r.GetUserByIdAsync(_userId)).ReturnsAsync(new User { UserId = _userId, IsActive = false });

        await AssertRejectedAsync(_authDto);
    }

    [Fact]
    public async Task RefreshTokenAsync_ShouldReturnNull_WhenUserHasNoRole()
    {
        _roleGetterMock.Setup(r => r.GetRoleNameByUserIdAsync(_userId)).ReturnsAsync((string?)null);

        await AssertRejectedAsync(_authDto);
    }

    private async Task AssertRejectedAsync(AuthDtoRefreshToken authDto)
    {
        Assert.Null(await _service.RefreshTokenAsync(authDto));
        _tokenMock.Verify(t => t.CreateToken(It.IsAny<Guid?>(), It.IsAny<string?>()), Times.Never);
    }
}
