using System.Security.Claims;
using Laboratoire.Application.ServicesContracts;
using Laboratoire.Domain.Entity;
using Laboratoire.UI.Controllers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Rotativa.AspNetCore;

namespace Laboratoire.Test.Unit.Controllers;

public class PaymentReportControllerTest
{
    private readonly Mock<IPaymentReportGetterService> _service = new();
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _ownId = Guid.NewGuid();
    private readonly Guid _otherId = Guid.NewGuid();

    private PaymentReportController Controller(string role)
    {
        var environment = new Mock<IWebHostEnvironment>();
        environment.Setup(e => e.WebRootPath).Returns("wwwroot");
        var identity = new ClaimsIdentity(
            [new("userId", _userId.ToString()), new(ClaimTypes.Role, role)], "test");
        return new(_service.Object, environment.Object)
        {
            ControllerContext = new() { HttpContext = new DefaultHttpContext { User = new(identity) } }
        };
    }

    private void SetOwnPartner(Guid? partnerId)
    => _service.Setup(s => s.GetPartnerIdByUserAsync(_userId)).ReturnsAsync(partnerId);

    [Fact]
    public async Task GetReport_ShouldLimitPartnerToOwnData_WhenAnotherIsAsked()
    {
        SetOwnPartner(_ownId);

        Assert.IsType<OkObjectResult>(await Controller("projetista").GetReportAsync(2026, _otherId));

        _service.Verify(s => s.GetReportAsync(2026, _otherId, _ownId), Times.Once);
    }

    [Fact]
    public async Task GetReport_ShouldRefusePartnerWithoutRecord()
    {
        SetOwnPartner(null);

        var result = Assert.IsType<ObjectResult>(await Controller("projetista").GetReportAsync(2026, null));

        Assert.Equal(403, result.StatusCode);
        _service.Verify(s => s.GetReportAsync(It.IsAny<int?>(), It.IsAny<Guid?>(), It.IsAny<Guid?>()), Times.Never);
    }

    [Fact]
    public async Task GetReport_ShouldNotLimitReception()
    {
        await Controller("recepção").GetReportAsync(null, null);

        _service.Verify(s => s.GetReportAsync(null, null, null), Times.Once);
    }

    [Fact]
    public async Task GetPdf_ShouldRefusePartner_WhenItIsFromAnother()
    {
        SetOwnPartner(_ownId);

        var result = Assert.IsType<ObjectResult>(await Controller("projetista").GetPdfAsync(_otherId, 2026));

        Assert.Equal(403, result.StatusCode);
        _service.Verify(s => s.GetPartnerReportAsync(It.IsAny<int?>(), It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task GetPdf_ShouldReturnThePage_OrNotFound()
    {
        _service.Setup(s => s.GetPartnerReportAsync(2026, _ownId)).ReturnsAsync(new PaymentReport());

        Assert.IsType<ViewAsPdf>(await Controller("admin").GetPdfAsync(_ownId, 2026));
        Assert.IsType<NotFoundObjectResult>(await Controller("admin").GetPdfAsync(_otherId, 2026));
    }
}
