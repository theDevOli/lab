using Laboratoire.Application.DTO;
using Laboratoire.Domain.Entity;
using Laboratoire.Domain.ObjectValues;

namespace Laboratoire.Application.Mapper;

public static class AuthMapper
{
    public static Auth FromDb(this AuthDtoDb dto)
    => new(dto.UserId, new Password(dto.PasswordSalt!, dto.PasswordHash!));
}
