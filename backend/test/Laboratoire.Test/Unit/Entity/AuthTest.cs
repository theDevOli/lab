using Laboratoire.Domain.Entity;
using Laboratoire.Domain.Exceptions;
using Laboratoire.Domain.ObjectValues;

namespace Laboratoire.Test.Unit.Entity;

public class AuthTest
{
    [Fact]
    public void ChangePassword_ShouldReplacePasswordAndKeepUser()
    {
        var userId = Guid.NewGuid();
        var auth = new Auth(userId, new Password([1], [2]));
        var newPassword = new Password([3], [4]);

        auth.ChangePassword(newPassword);

        Assert.Equal(userId, auth.UserId);
        Assert.Same(newPassword, auth.Password);
    }

    [Fact]
    public void ChangePassword_ShouldThrow_WhenPasswordIsNull()
    {
        var auth = new Auth(Guid.NewGuid(), new Password([1], [2]));

        Assert.Throws<InvalidAuthException>(() => auth.ChangePassword(null!));
    }
}
