using HRMLite.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Controllers.Api;

[ApiController, Route("api/reports"), Authorize(Roles = "HR,Admin")]
public class ReportsApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var totalEmployees = await db.NhanViens.CountAsync(x => !x.IsDeleted && x.TrangThai == "Đang làm", ct);
        var todayRows = await db.BangCongs.Where(x => x.Ngay == today).ToListAsync(ct);
        var present = todayRows.Count(x => x.TrangThai == "Đúng giờ" || x.TrangThai == "Đi trễ" || x.TrangThai == "Về sớm" || x.TrangThai == "Đi trễ/Về sớm");
        var late = todayRows.Count(x => x.TrangThai.Contains("Đi trễ"));
        var early = todayRows.Count(x => x.TrangThai.Contains("Về sớm"));
        var pendingLeave = await db.NghiPheps.CountAsync(x => x.TrangThai == "Pending", ct);
        var onLeaveToday = await db.NghiPheps.CountAsync(x => x.TrangThai == "Approved"
            && x.LoaiNghi.Contains("phép") && x.TuNgay <= today && x.DenNgay >= today, ct);
        var payrollCost = await db.BangLuongs.Where(x => x.Thang == today.Month && x.Nam == today.Year)
            .Select(x => (decimal?)x.TongTien).FirstOrDefaultAsync(ct) ?? 0m;
        var departments = await db.PhongBans.Where(x => !x.IsDeleted).Select(d => new {
            d.TenPhongBan,
            Employees = d.NhanViens.Count(e => !e.IsDeleted && e.TrangThai == "Đang làm")
        }).ToListAsync(ct);
        var lateEmployees = await db.BangCongs.Include(x => x.NhanVien)
            .Where(x => x.Ngay == today && x.TrangThai.Contains("Đi trễ"))
            .Select(x => new { x.NhanVien!.MaNhanVien, x.NhanVien.HoTen, x.TrangThai })
            .ToListAsync(ct);
        var expiringContracts = await db.HopDongs.Include(x => x.NhanVien)
            .Where(x => x.NgayKetThuc != null && x.NgayKetThuc >= today && x.NgayKetThuc <= today.AddDays(30))
            .Select(x => new { EmployeeName = x.NhanVien!.HoTen, x.SoHopDong, x.NgayKetThuc })
            .ToListAsync(ct);
        return Ok(new {
            totalEmployees, presentToday = present, lateToday = late, earlyToday = early,
            onLeaveToday, pendingLeave, payrollCost, month = monthStart.ToString("yyyy-MM"),
            attendanceRate = totalEmployees == 0 ? 0 : Math.Round(present * 100m / totalEmployees, 2),
            departments, lateEmployees, expiringContracts
        });
    }
}
