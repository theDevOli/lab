using Laboratoire.Application.DTO;
using Laboratoire.Application.ServicesContracts;
using Laboratoire.Application.Utils;
using Laboratoire.Domain.Utils;
using Laboratoire.UI.Utils;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Laboratoire.UI.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
[Authorize(Policy = Policy.Workers)]
public class AnalysisTypeController
(
    IAnalysisTypeGetterService getterService,
    IAnalysisTypeSaverService saverService,
    ReportLayout reportLayout
)
: ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAllAsync()
    {
        var analysisTypes = await getterService.GetAllAsync();
        foreach (var analysisType in analysisTypes)
        {
            analysisType.LayoutFile = ReportLayout.FileFor(analysisType.LabelName);
            analysisType.HasOwnLayout = reportLayout.HasOwn(analysisType.LabelName);
        }

        return Ok(ApiResponse<IEnumerable<AnalysisTypeDtoGet>>.Success(analysisTypes));
    }

    [HttpPost]
    [Authorize(Roles = "admin,químico")]
    public async Task<IActionResult> AddAsync([FromBody] AnalysisTypeDtoSave dto)
    {
        var error = await saverService.AddAsync(dto);
        if (error.IsNotSuccess())
            return StatusCode(error.StatusCode, ApiResponse<object>.Failure(error.Message!, error.StatusCode));

        return StatusCode(201, ApiResponse<string>.Success(SuccessMessage.Added));
    }

    [HttpPut("{catalogId}")]
    [Authorize(Roles = "admin,químico")]
    public async Task<IActionResult> UpdateAsync([FromRoute] int catalogId, [FromBody] AnalysisTypeDtoSave dto)
    {
        var error = await saverService.UpdateAsync(catalogId, dto);
        if (error.IsNotSuccess())
            return StatusCode(error.StatusCode, ApiResponse<object>.Failure(error.Message!, error.StatusCode));

        return Ok(ApiResponse<string>.Success(SuccessMessage.Updated));
    }
}
