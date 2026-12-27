using Laboratoire.Domain.Entity;

namespace Laboratoire.Test.Unit.Entity;

public class ProtocolTest
{
    [Fact]
    public void LinkCrops_ShouldUseTheProtocolNumber()
    {
        var links = new Protocol { ProtocolId = "0001/2026" }.LinkCrops([3, 5]);

        Assert.Equal([3, 5], links!.Select(link => link.CropId));
        Assert.All(links!, link => Assert.Equal("0001/2026", link.ProtocolId));
    }

    [Fact]
    public void LinkCrops_ShouldReturnNull_WhenThereAreNoCrops()
    => Assert.Null(new Protocol().LinkCrops(null));

    [Fact]
    public void CreateSpot_ShouldPromiseTheReportInThreeDays()
    {
        var clientId = Guid.NewGuid();

        var spot = Protocol.CreateSpot(clientId, Protocol.SpotPropertyId, new DateTime(2026, 12, 30));

        Assert.Equal(clientId, spot.ClientId);
        Assert.Equal(1, spot.PropertyId);
        Assert.Equal(2, spot.CatalogId);
        Assert.Equal(new DateTime(2027, 1, 2), spot.ReportDate);
        Assert.True(spot.IsCollectedByClient);
        Assert.Null(spot.CashFlowId);
        Assert.Null(spot.ReportId);
    }
}
