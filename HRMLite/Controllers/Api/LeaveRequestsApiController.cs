using HRMLite.Data;
using HRMLite.Models;
using HRMLite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Controllers.Api;

public record CreateLeaveRequest(string LeaveType, DateTime StartDate, DateTime EndDate, string Reason, bool IsEmergency, decimal OvertimeHours = 0, DateTime? ProposedCheckIn = null, DateTime? ProposedCheckOut = null);
public record ReviewLeaveRequest(bool Approve, string? Reason);

[ApiController, AutoValidateAntiforgeryToken, Route("api/leave-requests"), Authorize]
public class LeaveRequestsApiController(LeaveService service, UserManager<AppUser> users, ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user == null) return Unauthorized();
        var query = db.NghiPheps.Include(x => x.NhanVien).AsQueryable();
        if (!User.IsInRole("HR") && !User.IsInRole("HRManager") && !User.IsInRole("Admin") && !User.IsInRole("Manager"))
        {
            if (user.NhanVienId == null) return Forbid();
            query = query.Where(x => x.NhanVienId == user.NhanVienId);
        }
        var rows = await query.OrderByDescending(x => x.NgayTao).Select(x => new {
            x.Id, x.NhanVienId, EmployeeName = x.NhanVien!.HoTen, x.LoaiNghi,
            x.TuNgay, x.DenNgay, x.SoNgayNghi, x.SoGioOT, x.LyDo, x.TrangThai, x.LaDotXuat, x.LyDoTuChoi
        }).ToListAsync(ct);
        return Ok(rows);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateLeaveRequest input, CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        if (user?.NhanVienId == null) return Forbid();
        var result = await service.CreateAsync(user.NhanVienId.Value, input.LeaveType,
            input.StartDate, input.EndDate, input.Reason, input.IsEmergency, DateTime.Now, input.OvertimeHours, input.ProposedCheckIn, input.ProposedCheckOut, ct);
        return result.Success ? CreatedAtAction(nameof(List), result) : BadRequest(result);
    }

    [HttpPut("{id:int}/approve"), Authorize(Roles = "HR,HRManager,Admin,Manager")]
    public async Task<IActionResult> Review(int id, ReviewLeaveRequest input, CancellationToken ct)
    {
        var user = await users.GetUserAsync(User);
        var result = await service.ReviewAsync(id, user?.Id ?? 0, input.Approve, input.Reason, ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
