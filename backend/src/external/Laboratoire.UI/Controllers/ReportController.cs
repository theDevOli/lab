using Microsoft.AspNetCore.Mvc;

using Laboratoire.Domain.Entity;
using Laboratoire.Application.Utils;
using Laboratoire.Application.DTO;
using Laboratoire.Application.ServicesContracts;
using Microsoft.AspNetCore.Authorization;
using Rotativa.AspNetCore;
using QRCoder;
using Laboratoire.Application.Mapper;
using Laboratoire.Domain.Utils;
using Laboratoire.UI.Utils;

namespace Laboratoire.UI.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
public class ReportController
(
    IReportAdderService reportAdderService,
    IReportGetterByIdService reportGetterByIdService,
    IReportGetterService reportGetterService,
    IReportGetterPDFService reportGetterPDFService,
    IReportPatchService reportPatchService,
    IReportBatchService reportBatchService,
    IReportRectificationService rectificationService,
    IWebHostEnvironment environment,
    ReportLayout reportLayout
) : Controller
{
    [HttpGet]
    [Authorize(Policy =Policy.Workers)]
    public async Task<IActionResult> GetAllReportsAsync()
    {
        var reports = await reportGetterService.GetAllReportsAsync();
        return Ok(ApiResponse<IEnumerable<Report>>.Success(reports));
    }

    [HttpGet("{reportId}")]
    [Authorize(Policy =Policy.Workers)]
    public async Task<IActionResult> GetReportByIdAsync([FromRoute] Guid reportId)
    {
        var report = await reportGetterByIdService.GetReportByIdAsync(reportId);
        if (report is null)
            return NotFound(ApiResponse<object>.Failure("The record was not found.", 404));

        return Ok(ApiResponse<Report>.Success(report));
    }

    [HttpPost]
    [Authorize(Policy =Policy.Workers)]
    public async Task<IActionResult> AddReportAsync([FromBody] ReportDtoAdd reportDto)
    {
        var periodError = rectificationService.CheckPeriod([reportDto.ProtocolId]);
        if (periodError.IsNotSuccess())
            return StatusCode(periodError.StatusCode, ApiResponse<object>.Failure(periodError.Message!, periodError.StatusCode));

        var addError = await reportAdderService.AddReportAsync(reportDto);
        if (addError.IsNotSuccess())
            return StatusCode(addError.StatusCode, ApiResponse<object>.Failure(addError.Message!, addError.StatusCode));

        return Ok(ApiResponse<string>.Success(SuccessMessage.Added));
    }

    [HttpPatch("{reportId}")]
    [Authorize(Policy =Policy.Workers)]
    public async Task<IActionResult> PatchReportAsync([FromRoute] Guid reportId, [FromBody] ReportPatch reportPatch)
    {
        var report = reportPatch.ToReport();
        if (reportId != report.ReportId)
            return BadRequest(ApiResponse<object>.Failure("The ID from route do not match within ID from body request", 400));

        var periodError = await rectificationService.CheckPeriodAsync(reportId);
        if (periodError.IsNotSuccess())
            return StatusCode(periodError.StatusCode, ApiResponse<object>.Failure(periodError.Message!, periodError.StatusCode));

        var updateError = await reportPatchService.PatchReportAsync(report);
        await rectificationService.RecordAsync(new() { ReportId = reportId }, User.GetUserId());
        if (updateError.IsNotSuccess())
            return StatusCode(updateError.StatusCode, ApiResponse<object>.Failure(updateError.Message!, updateError.StatusCode));

        return Ok(ApiResponse<string>.Success(SuccessMessage.Updated));
    }

    [HttpPost("Results")]
    [Authorize(Policy = Policy.Workers)]
    public async Task<IActionResult> SaveResultsAsync([FromBody] ProtocolResults[] batch)
    {
        var protocolIds = batch.Select(item => item.ProtocolId!).ToArray();
        var periodError = rectificationService.CheckPeriod(protocolIds);
        if (periodError.IsNotSuccess())
            return StatusCode(periodError.StatusCode, ApiResponse<object>.Failure(periodError.Message!, periodError.StatusCode));

        var error = await reportBatchService.SaveResultsAsync(batch);
        await rectificationService.RecordAsync(new() { ProtocolIds = protocolIds }, User.GetUserId());
        if (error.IsNotSuccess())
            return StatusCode(error.StatusCode, ApiResponse<object>.Failure(error.Message!, error.StatusCode));

        return Ok(ApiResponse<string>.Success(SuccessMessage.Updated));
    }

    [HttpGet("{reportId}/Rectifications")]
    [Authorize(Policy = Policy.Workers)]
    public async Task<IActionResult> GetRectificationsAsync([FromRoute] Guid reportId)
    => Ok(ApiResponse<IEnumerable<Rectification>>.Success(await rectificationService.GetRectificationsAsync(reportId)));

    [AllowAnonymous]
    [HttpGet("GenerateReport/{reportId}")]
    public async Task<IActionResult> GenerateReport([FromRoute] Guid reportId)
    {
        var pdf = await reportGetterPDFService.GetReportPDFAsync(reportId);
        if (pdf is null)
            return NotFound(ApiResponse<object>.Failure(ErrorMessage.NotFound, 404));

        if (!pdf.IsReleased(BrazilClock.Today))
            return StatusCode(403, ApiResponse<object>.Failure(ErrorMessage.ReportNotReleased(pdf.ReportDate!.Value), 403));

        var url = $"{Request.Scheme}://{Request.Host}{Request.Path}";

        using (QRCodeGenerator qrGenerator = new QRCodeGenerator())
        using (QRCodeData qrCodeData = qrGenerator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q))
        using (PngByteQRCode qrCode = new PngByteQRCode(qrCodeData))
        {
            byte[] qrCodeImage = qrCode.GetGraphic(20);
            string base64Image = Convert.ToBase64String(qrCodeImage);
            pdf.QRCode = "data:image/png;base64," + base64Image;
        }
        return new ViewAsPdf(reportLayout.For(pdf.LabelName), pdf)
        {
            FileName = $"Relatorio_LabSolo_{pdf?.ProtocolId}.pdf",
            PageSize = Rotativa.AspNetCore.Options.Size.A4,
            PageMargins = new Rotativa.AspNetCore.Options.Margins()
            {
                Top = 40,
                Bottom = 30,
                Left = 5,
                Right = 5
            },
            CustomSwitches = GetPdfSwitches(),
        };
    }

    // O laudo não usa JavaScript, então a espera padrão do wkhtmltopdf por
    // página, cabeçalho e rodapé é dispensada. Ele só lê arquivos de wwwroot.
    private string GetPdfSwitches()
    {
        var root = environment.WebRootPath;
        var header = Path.Combine(root, "report", "header.html");
        var footer = Path.Combine(root, "report", "footer.html");

        return $"--allow \"{root}\" --javascript-delay 0"
            + $" --header-html \"{header}\" --header-spacing 2"
            + $" --footer-html \"{footer}\" --footer-spacing 4";
    }
}
