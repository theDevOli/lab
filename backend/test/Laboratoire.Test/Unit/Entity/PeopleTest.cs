using Laboratoire.Domain.Entity;
using Laboratoire.Domain.ObjectValues;

namespace Laboratoire.Test.Unit.Entity;

public class PeopleTest
{
    [Fact]
    public void Client_ShouldSignInWithTheTaxId()
    {
        var user = new Client { ClientTaxId = "11122233344" }.CreateUser();

        Assert.Equal(5, user.RoleId);
        Assert.Equal("11122233344", user.Username);
        Assert.True(user.IsActive);
    }

    [Fact]
    public void Partner_ShouldBeCreatedWithoutUsername()
    {
        var user = new Partner { PartnerName = "Ana" }.CreateUser();

        Assert.Equal(4, user.RoleId);
        Assert.Null(user.Username);
        Assert.True(user.IsActive);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(null, true)]
    public void User_ShouldBeBlocked_OnlyWhenInactive(bool? isActive, bool expected)
    => Assert.Equal(expected, new User { IsActive = isActive }.CanSignIn());

    [Fact]
    public void ToggleStatus_ShouldInvertTheStatus()
    {
        var user = new User { IsActive = true };

        user.ToggleStatus();
        Assert.False(user.IsActive);

        user.ToggleStatus();
        Assert.True(user.IsActive);
    }

    [Fact]
    public void Password_ShouldMatchOnlyTheSameHash()
    {
        var password = new Password([1], [2, 3]);

        Assert.True(password.Matches([2, 3]));
        Assert.False(password.Matches([2, 4]));
        Assert.False(password.Matches([2]));
    }

    [Fact]
    public void Chemical_ShouldLinkItsHazards()
    {
        var links = new Chemical { ChemicalId = 9 }.LinkHazards([1, null]);

        Assert.Equal([1, null], links!.Select(link => link.HazardId));
        Assert.All(links!, link => Assert.Equal(9, link.ChemicalId));
        Assert.Null(new Chemical().LinkHazards(null));
        Assert.Single(new Chemical { ChemicalId = 9 }.LinkHazards([2, 2])!);
    }
}
