using HRMLite.Data;
using HRMLite.Models;
using HRMLite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Controllers;

[Authorize]
public class NghiPhepController(ApplicationDbContext db, LeaveService leave, UserManager<AppUser> users) : Controller
{
    public async Task<IActionResult> Index()
    {
        var query = db.NghiPheps.Include(x => x.NhanVien).AsQueryable();
        if (!User.IsInRole("HR") && !User.IsInRole("HRManager") && !User.IsInRole("Admin") && !User.IsInRole("Manager"))
        {
            var user = await users.GetUserAsync(User);
            if (user?.NhanVienId == null) return Forbid();
            query = query.Where(x => x.NhanVienId == user.NhanVienId);
        }
        return View(await query.OrderByDescending(x => x.NgayTao).ToListAsync());
    }

    [HttpGet] public IActionResult Create() => View();
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string leaveType, DateTime startDate, DateTime endDate, string reason, bool emergency, decimal overtimeHours = 0, DateTime? proposedCheckIn = null, DateTime? proposedCheckOut = null)
    {
        var user = await users.GetUserAsync(User);
        if (user?.NhanVienId == null) return Forbid();
        var result = await leave.CreateAsync(user.NhanVienId.Value, leaveType, startDate, endDate, reason, emergency, DateTime.Now, overtimeHours, proposedCheckIn, proposedCheckOut);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return result.Success ? RedirectToAction(nameof(Index)) : View();
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "HR,HRManager,Admin,Manager")]
    public async Task<IActionResult> Review(int id, bool approve, string? reason)
    {
        var user = await users.GetUserAsync(User);
        var result = await leave.ReviewAsync(id, user?.Id ?? 0, approve, reason);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
