using System.Security.Claims;
using HRMLite.Models;
using HRMLite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace HRMLite.Controllers.Api;

[ApiController, AutoValidateAntiforgeryToken, Route("api/attendance"), Authorize]
public class AttendanceApiController(AttendanceService service, UserManager<AppUser> users) : ControllerBase
{
    [HttpPost("checkin")]
    public async Task<IActionResult> CheckIn(CancellationToken ct)
    {
        var employeeId = await GetEmployeeId(ct);
        if (employeeId == null) return Forbid();
        var result = await service.CheckInAsync(employeeId.Value, DateTime.Now, ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("checkout")]
    public async Task<IActionResult> CheckOut(CancellationToken ct)
    {
        var employeeId = await GetEmployeeId(ct);
        if (employeeId == null) return Forbid();
        var result = await service.CheckOutAsync(employeeId.Value, DateTime.Now, ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    private async Task<int?> GetEmployeeId(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        return user?.NhanVienId;
    }
}
