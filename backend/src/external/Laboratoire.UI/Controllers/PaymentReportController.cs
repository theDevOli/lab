using Laboratoire.Application.ServicesContracts;
using Laboratoire.Application.Utils;
using Laboratoire.Domain.Entity;
using Laboratoire.UI.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Laboratoire.UI.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Authorize(Roles = $"admin,recepção,{PartnerRole}")]
public class PaymentReportController
(
    IPaymentReportGetterService paymentReportGetterService,
    IWebHostEnvironment environment
) : Controller
{
    private const string PartnerRole = "projetista";

    [HttpGet]
    public async Task<IActionResult> GetReportAsync([FromQuery] int? year, [FromQuery] Guid? partnerId)
    {
        var ownId = await GetOwnPartnerIdAsync();
        if (IsPartner() && ownId is null)
            return Forbidden();

        var report = await paymentReportGetterService.GetReportAsync(year, partnerId, ownId);
        return Ok(ApiResponse<PaymentReport>.Success(report));
    }

    [HttpGet("{partnerId}/PDF")]
    public async Task<IActionResult> GetPdfAsync([FromRoute] Guid partnerId, [FromQuery] int? year)
    {
        if (IsPartner() && await GetOwnPartnerIdAsync() != partnerId)
            return Forbidden();

        var report = await paymentReportGetterService.GetPartnerReportAsync(year, partnerId);
        if (report is null)
            return NotFound(ApiResponse<object>.Failure(ErrorMessage.NotFound, 404));

        return PdfPage.Create("/Views/Payment/PaymentReport.cshtml", report, "Pagamentos_LabSolo.pdf", environment, hasFooter: false);
    }

    private bool IsPartner() => User.IsInRole(PartnerRole);

    // O projetista só vê o próprio relatório, seja qual for o filtro pedido.
    private async Task<Guid?> GetOwnPartnerIdAsync()
    => IsPartner() ? await paymentReportGetterService.GetPartnerIdByUserAsync(User.GetUserId()) : null;

    private ObjectResult Forbidden()
    => StatusCode(403, ApiResponse<object>.Failure(ErrorMessage.OtherPartnerPayments, 403));
}
