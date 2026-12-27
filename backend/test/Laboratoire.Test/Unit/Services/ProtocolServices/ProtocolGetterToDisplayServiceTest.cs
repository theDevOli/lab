using Laboratoire.Application.DTO;
using Laboratoire.Application.Services.ProtocolServices;
using Laboratoire.Application.ServicesContracts;
using Laboratoire.Domain.Entity;
using Laboratoire.Domain.RepositoryContracts;
using Microsoft.Extensions.Logging;
using Moq;

namespace Laboratoire.Test.Unit.Services.ProtocolServices;

public class ProtocolGetterToDisplayServiceTest
{
    private const int Year = 2025;
    private readonly Mock<IProtocolRepository> _protocols = new();
    private readonly Mock<ICropsNormalizationRepository> _crops = new();
    private readonly Mock<IPartnerGetterByIdService> _partners = new();
    private readonly ProtocolGetterToDisplayService _service;

    public ProtocolGetterToDisplayServiceTest()
    {
        _protocols.Setup(r => r.GetProtocolListAsync<ProtocolDtoList>(Year, It.IsAny<Guid?>(), It.IsAny<Guid?>()))
            .ReturnsAsync([new() { ProtocolId = "0001/2025" }]);
        _service = new(_protocols.Object, _crops.Object, _partners.Object, Mock.Of<ILogger<ProtocolGetterToDisplayService>>());
    }

    private void VerifyFilter(Guid? clientId, Guid? officeId)
    => _protocols.Verify(r => r.GetProtocolListAsync<ProtocolDtoList>(Year, clientId, officeId), Times.Once);

    [Fact]
    public async Task GetProtocolListAsync_ShouldReturnAll_WhenNoFilter()
    {
        Assert.Single(await _service.GetProtocolListAsync(Year));
        VerifyFilter(null, null);
    }

    [Fact]
    public async Task GetProtocolListAsync_ShouldFilterByClient()
    {
        var clientId = Guid.NewGuid();

        Assert.Single(await _service.GetProtocolListAsync(Year, clientId));
        VerifyFilter(clientId, null);
    }

    [Fact]
    public async Task GetProtocolListAsync_ShouldFilterByOfficeOfThePartner()
    {
        var (partnerId, officeId) = (Guid.NewGuid(), Guid.NewGuid());
        _partners.Setup(p => p.GetPartnerByIdAsync(partnerId)).ReturnsAsync(new Partner { PartnerId = partnerId, OfficeId = officeId });

        Assert.Single(await _service.GetProtocolListAsync(Year, partnerId, true));
        VerifyFilter(null, officeId);
    }

    [Fact]
    public async Task GetProtocolListAsync_ShouldReturnNothing_WhenPartnerHasNoOffice()
    {
        Assert.Empty(await _service.GetProtocolListAsync(Year, Guid.NewGuid(), true));
        _protocols.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetDisplayProtocolAsync_ShouldBringResultsAndCrops()
    {
        const string id = "0001/2025";
        _protocols.Setup(r => r.GetDisplayProtocolAsync<ProtocolDtoDisplayDb>(id))
            .ReturnsAsync(new ProtocolDtoDisplayDb { ProtocolId = id, Results = ["{\"ParameterId\":3}"] });
        _crops.Setup(r => r.GetCropsByProtocolIdAsync(id))
            .ReturnsAsync([new() { CropId = 1, Recommendation = new() { CropId = 1 } }, new() { CropId = 2 }]);

        var protocol = await _service.GetDisplayProtocolAsync(id);

        Assert.True(protocol?.HasResults);
        Assert.Equal([1, 2], protocol?.Crops!);
        Assert.Single(protocol?.Recommendations!);
    }

    [Fact]
    public async Task GetDisplayProtocolAsync_ShouldReturnNull_WhenNotFound()
    => Assert.Null(await _service.GetDisplayProtocolAsync("9999/2025"));
}
