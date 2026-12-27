using Laboratoire.Application.ServicesContracts;
using Laboratoire.Application.Utils;
using Laboratoire.Domain.Entity;
using Laboratoire.UI.Controllers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Rotativa.AspNetCore;

namespace Laboratoire.Test.Unit.Controllers;

public class ReportControllerTest
{
    private readonly Mock<IReportGetterPDFService> _reportGetterPDFServiceMock = new();
    private readonly ReportController _controller;
    private const string WebRoot = "/site com espaço/wwwroot";

    public ReportControllerTest()
    {
        _controller = new ReportController(
            Mock.Of<IReportAdderService>(),
            Mock.Of<IReportGetterByIdService>(),
            Mock.Of<IReportGetterService>(),
            _reportGetterPDFServiceMock.Object,
            Mock.Of<IReportPatchService>(),
            Mock.Of<IWebHostEnvironment>(e => e.WebRootPath == WebRoot)
        )
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    private Task<IActionResult> GenerateReportAsync(DateTime? reportDate)
    {
        _reportGetterPDFServiceMock.Setup(s => s.GetReportPDFAsync(It.IsAny<Guid?>()))
            .ReturnsAsync(new ReportPDF { ProtocolId = "0001/2026", LabelName = "Solo", ReportDate = reportDate });

        return _controller.GenerateReport(Guid.NewGuid());
    }

    [Fact]
    public async Task GenerateReport_ShouldReturnForbidden_WhenReportDateIsInTheFuture()
    {
        var reportDate = BrazilClock.Today.AddDays(1);

        var result = Assert.IsType<ObjectResult>(await GenerateReportAsync(reportDate));

        Assert.Equal(403, result.StatusCode);
        var response = Assert.IsType<ApiResponse<object>>(result.Value);
        Assert.Contains(reportDate.ToString("dd'/'MM'/'yyyy"), response.Error!.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(null)]
    public async Task GenerateReport_ShouldReturnPdf_WhenReportDateIsNotInTheFuture(int? daysFromToday)
    {
        DateTime? reportDate = daysFromToday is null
            ? null
            : BrazilClock.Today.AddDays(daysFromToday.Value);

        Assert.IsType<ViewAsPdf>(await GenerateReportAsync(reportDate));
    }

    [Fact]
    public async Task GenerateReport_ShouldReadHeaderAndFooterFromDisk()
    {
        var pdf = Assert.IsType<ViewAsPdf>(await GenerateReportAsync(null));

        Assert.Contains($"--allow \"{WebRoot}\"", pdf.CustomSwitches);
        Assert.Contains($"--header-html \"{Path.Combine(WebRoot, "report", "header.html")}\"", pdf.CustomSwitches);
        Assert.Contains($"--footer-html \"{Path.Combine(WebRoot, "report", "footer.html")}\"", pdf.CustomSwitches);
        Assert.DoesNotContain("http", pdf.CustomSwitches);
    }

    [Theory]
    [InlineData(2, 27)]
    [InlineData(3, 28)]
    public void BrazilClock_ShouldChangeDayAtBrazilianMidnight(int utcHour, int expectedDay)
    {
        var utcNow = new DateTime(2026, 12, 28, utcHour, 0, 0, DateTimeKind.Utc);

        Assert.Equal(expectedDay, BrazilClock.ToDate(utcNow).Day);
    }
}
