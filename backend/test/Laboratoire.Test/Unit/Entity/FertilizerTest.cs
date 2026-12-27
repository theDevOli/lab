using Laboratoire.Domain.Entity;
using Laboratoire.Domain.ObjectValues;

namespace Laboratoire.Test.Unit.Entity;

public class FertilizerTest
{
    private static Fertilizer Create(int n, int p, int k, string proportion)
    => new() { Nitrogen = n, Phosphorus = p, Potassium = k, Proportion = proportion };

    [Fact]
    public void GetFormulation_ShouldJoinTheThreeQuantities()
    => Assert.Equal("10-30-10", Create(10, 30, 10, "1-3-1").GetFormulation());

    [Theory]
    [InlineData(80, 240, 80, "1-3-1")]
    [InlineData(0, 50, 100, "0-1-2")]
    [InlineData(80, 50, 60, "1-1-1")]
    [InlineData(0, 0, 0, "--")]
    public void Simplify_ShouldDivideBySmallestNonZero(int n, int p, int k, string expected)
    => Assert.Equal(expected, new Npk(n, p, k).Simplify().ToString());

    [Fact]
    public void ChooseFor_ShouldPreferTheSameProportion()
    {
        Fertilizer[] fertilizers = [Create(1, 3, 9, "x"), Create(10, 30, 10, "1-3-1")];

        Assert.Same(fertilizers[1], Fertilizer.ChooseFor(new Npk(80, 240, 80), fertilizers));
    }

    [Theory]
    [InlineData(1, 3, 9)]
    [InlineData(1, 9, 1)]
    [InlineData(9, 3, 1)]
    public void ChooseFor_ShouldAcceptTwoEqualNumbers_WhenProportionIsMissing(int n, int p, int k)
    {
        Fertilizer[] fertilizers = [Create(20, 20, 20, "1-1-1"), Create(n, p, k, "x")];

        Assert.Same(fertilizers[1], Fertilizer.ChooseFor(new Npk(80, 240, 80), fertilizers));
    }

    [Fact]
    public void ChooseFor_ShouldUseTheFirst_WhenNothingMatches()
    {
        Fertilizer[] fertilizers = [Create(20, 20, 20, "1-1-1"), Create(4, 14, 8, "2-7-4")];

        Assert.Same(fertilizers[0], Fertilizer.ChooseFor(new Npk(80, 240, 80), fertilizers));
    }
}
