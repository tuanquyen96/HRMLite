using HRMLite.Data;
using HRMLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Controllers;

[Authorize(Roles = "Employee")]
public class PhieuLuongController(
    ApplicationDbContext db,
    UserManager<AppUser> userManager) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var user = await userManager.GetUserAsync(User);
        if (user?.NhanVienId == null)
            return Forbid();

        var payslips = await db.ChiTietBangLuongs
            .AsNoTracking()
            .Include(x => x.BangLuong)
            .Where(x => x.NhanVienId == user.NhanVienId
                && x.BangLuong != null
                && x.BangLuong.TrangThai == "Approved")
            .OrderByDescending(x => x.BangLuong!.Nam)
            .ThenByDescending(x => x.BangLuong!.Thang)
            .ToListAsync(ct);

        return View(payslips);
    }
}
