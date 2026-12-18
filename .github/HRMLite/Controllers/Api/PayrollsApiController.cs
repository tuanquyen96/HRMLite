using HRMLite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMLite.Controllers.Api;

public record CalculatePayrollRequest(int Month, int Year);

[ApiController, AutoValidateAntiforgeryToken, Route("api/payrolls"), Authorize(Roles = "HR,Admin")]
public class PayrollsApiController(PayrollService service) : ControllerBase
{
    [HttpPost("calculate")]
    public async Task<IActionResult> Calculate(CalculatePayrollRequest input, CancellationToken ct)
    {
        var result = await service.CalculateAsync(input.Month, input.Year, ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
