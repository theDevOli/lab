using Laboratoire.Application.DTO;
using Laboratoire.Application.Services.ReportServices;
using Laboratoire.Application.ServicesContracts;
using Laboratoire.Application.Utils;
using Laboratoire.Domain.Entity;
using Laboratoire.Domain.RepositoryContracts;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Laboratoire.Test.Unit.Services.ReportServices;

public class ReportRectificationServiceTest
{
    private static readonly int ClosedYear = BrazilClock.Today.Year - 4;
    private static readonly Guid ClientId = Guid.NewGuid();
    private static readonly Guid ReportId = Guid.NewGuid();
    private readonly Mock<IProtocolRepository> _protocols = new();
    private readonly Mock<IReportRepository> _reports = new();
    private readonly Mock<ICropsNormalizationRepository> _crops = new();
    private readonly Mock<IReportGetterPDFService> _pdf = new();
    private readonly ReportRectificationService _service;

    public ReportRectificationServiceTest()
    {
        _protocols.Setup(r => r.GetProtocolByProtocolIdAsync(It.IsAny<string>()))
            .ReturnsAsync(new Protocol { ClientId = ClientId, ReportId = ReportId, EntryDate = new(ClosedYear, 5, 1) });
        _reports.Setup(r => r.GetReportByIdAsync(ReportId))
            .ReturnsAsync(new Report { Results = [new() { ParameterId = 1, ValueA = 2 }] });
        _crops.Setup(r => r.GetCropByReportIdAsync(ReportId)).ReturnsAsync([new() { CropId = 4 }]);
        _service = new(_protocols.Object, _reports.Object, _crops.Object, _pdf.Object,
            NullLogger<ReportRectificationService>.Instance);
    }

    private static ProtocolDtoUpdate Update(int year)
    => new()
    {
        ProtocolId = $"0001/{year}",
        ClientId = ClientId,
        ReportId = ReportId,
        EntryDate = new(ClosedYear, 5, 1),
        Results = [new() { ParameterId = 1, ValueA = 2 }],
        Crops = [4],
        TotalPaid = 50,
    };

    [Fact]
    public async Task OldProtocol_ShouldAcceptOnlyThePayment()
    {
        Assert.False((await _service.CheckPeriodAsync(Update(ClosedYear))).IsNotSuccess());

        Action<ProtocolDtoUpdate>[] changes =
        [
            dto => dto.ClientId = Guid.NewGuid(),
            dto => dto.Results![0].ValueA = 3,
            dto => dto.Crops = null,
            dto => dto.EntryDate = new(ClosedYear, 5, 2),
        ];
        foreach (var change in changes)
        {
            var dto = Update(ClosedYear);
            change(dto);
            var error = await _service.CheckPeriodAsync(dto);

            Assert.Equal(400, error.StatusCode);
            Assert.Contains($"0001/{ClosedYear}", error.Message);
        }
    }

    [Fact]
    public async Task ProtocolInThePeriod_ShouldAcceptChanges()
    {
        var dto = Update(ClosedYear + 1);
        dto.ClientId = Guid.NewGuid();

        Assert.False((await _service.CheckPeriodAsync(dto)).IsNotSuccess());
        Assert.True(_service.CheckPeriod([$"0001/{ClosedYear + 1}", $"0002/{ClosedYear}"]).IsNotSuccess());
    }

    [Fact]
    public async Task Record_ShouldNotFail_BecauseTheChangeIsAlreadySaved()
    {
        var userId = Guid.NewGuid();
        _reports.Setup(r => r.GetIssuedReportIdsAsync(It.IsAny<IssuedReportFilter>(), ClosedYear + 1)).ReturnsAsync([ReportId]);
        _pdf.Setup(s => s.RectifyAsync(ReportId, userId)).ThrowsAsync(new InvalidOperationException());

        await _service.RecordAsync(new() { ClientId = ClientId }, userId);

        _pdf.Verify(s => s.RectifyAsync(ReportId, userId), Times.Once);
    }
}
