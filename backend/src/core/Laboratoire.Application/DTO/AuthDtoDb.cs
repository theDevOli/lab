namespace Laboratoire.Application.DTO;

public sealed class AuthDtoDb
{
    public Guid? UserId { get; set; }
    public byte[]? PasswordSalt { get; set; }
    public byte[]? PasswordHash { get; set; }
}
