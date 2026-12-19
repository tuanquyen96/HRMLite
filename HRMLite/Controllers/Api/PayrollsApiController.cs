using HRMLite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRMLite.Controllers.Api;

public record CalculatePayrollRequest(int Month, int Year, int StandardWorkDays = 22);

[ApiController, AutoValidateAntiforgeryToken, Route("api/payrolls"), Authorize(Roles = "HR,HRManager,Admin,Manager")]
public class PayrollsApiController(PayrollService service) : ControllerBase
{
    [HttpPost("calculate")]
    public async Task<IActionResult> Calculate(CalculatePayrollRequest input, CancellationToken ct)
    {
        var result = await service.CalculateAsync(input.Month, input.Year, input.StandardWorkDays, ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
