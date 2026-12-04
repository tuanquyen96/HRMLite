using HRMLite.Data;
using HRMLite.Models;
using HRMLite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Controllers;

[Authorize]
public class ChamCongController(ApplicationDbContext db, AttendanceService attendance, UserManager<AppUser> users) : Controller
{
    public async Task<IActionResult> Index(DateTime? date)
    {
        var day = (date ?? DateTime.Today).Date;
        ViewBag.Date = day.ToString("yyyy-MM-dd");
        var query = db.BangCongs.Include(x => x.NhanVien).Include(x => x.ChiTiet).Where(x => x.Ngay == day);
        if (!User.IsInRole("HR") && !User.IsInRole("Admin") && !User.IsInRole("Manager"))
        {
            var user = await users.GetUserAsync(User);
            if (user?.NhanVienId == null) return Forbid();
            query = query.Where(x => x.NhanVienId == user.NhanVienId);
        }
        return View(await query.OrderBy(x => x.NhanVien!.MaNhanVien).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn()
    {
        var user = await users.GetUserAsync(User);
        if (user?.NhanVienId == null) return Forbid();
        var result = await attendance.CheckInAsync(user.NhanVienId.Value, DateTime.Now);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckOut()
    {
        var user = await users.GetUserAsync(User);
        if (user?.NhanVienId == null) return Forbid();
        var result = await attendance.CheckOutAsync(user.NhanVienId.Value, DateTime.Now);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }
}
