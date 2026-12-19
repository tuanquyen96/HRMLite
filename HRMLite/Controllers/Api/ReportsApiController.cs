using HRMLite.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Controllers.Api;

[ApiController, Route("api/reports"), Authorize(Roles = "HR,HRManager,Admin,Manager")]
public class ReportsApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(CancellationToken ct)
    {
        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var nextMonth = monthStart.AddMonths(1);
        var totalEmployees = await db.NhanViens.CountAsync(x => !x.IsDeleted && (x.TrangThai == "Đang làm" || x.TrangThai == "Thử việc"), ct);
        var todayRows = await db.BangCongs.Where(x => x.Ngay == today).ToListAsync(ct);
        var present = todayRows.Count(x => x.TrangThai is "Đúng giờ" or "Đi trễ" or "Về sớm" or "Đi trễ/Về sớm" or "Đã giải trình");
        var late = todayRows.Count(x => x.TrangThai.Contains("Đi trễ"));
        var early = todayRows.Count(x => x.TrangThai.Contains("Về sớm"));
        var pendingLeave = await db.NghiPheps.CountAsync(x => x.TrangThai == "Pending", ct);
        var onLeaveToday = await db.NghiPheps.CountAsync(x => x.TrangThai == "Approved"
            && x.LoaiNghi.Contains("phép") && x.TuNgay <= today && x.DenNgay >= today, ct);
        var payrollCost = await db.BangLuongs.Where(x => x.Thang == today.Month && x.Nam == today.Year)
            .Select(x => (decimal?)x.TongTien).FirstOrDefaultAsync(ct) ?? 0m;

        var departments = await db.PhongBans.Where(d => !d.IsDeleted).Select(d => new
        {
            d.Id,
            d.TenPhongBan,
            employees = d.NhanViens.Count(e => !e.IsDeleted && (e.TrangThai == "Đang làm" || e.TrangThai == "Thử việc"))
        }).ToListAsync(ct);

        var monthlyRows = await db.BangCongs.Where(x => x.Ngay >= monthStart && x.Ngay < nextMonth).ToListAsync(ct);
        var monthlyOnTime = monthlyRows.Count(x => x.TrangThai == "Đúng giờ");
        var monthlyLate = monthlyRows.Count(x => x.TrangThai.Contains("Đi trễ"));
        var monthlyLeave = await db.NghiPheps.CountAsync(x => x.TrangThai == "Approved"
            && x.LoaiNghi.Contains("phép") && x.TuNgay < nextMonth && x.DenNgay >= monthStart, ct);
        var monthlyCategoryTotal = monthlyOnTime + monthlyLate + monthlyLeave;
        var lateEmployees = await db.BangCongs.Include(x => x.NhanVien)
            .Where(x => x.Ngay == today && x.TrangThai.Contains("Đi trễ"))
            .Select(x => new { x.NhanVien!.MaNhanVien, x.NhanVien.HoTen, x.TrangThai })
            .ToListAsync(ct);
        var expiringContracts = await db.HopDongs.Include(x => x.NhanVien)
            .Where(x => x.IsActive && x.NgayKetThuc != null && x.NgayKetThuc >= today && x.NgayKetThuc <= today.AddDays(30))
            .Select(x => new { employeeName = x.NhanVien!.HoTen, x.SoHopDong, x.NgayKetThuc })
            .ToListAsync(ct);

        var trendStart = new DateTime(today.Year, today.Month, 1).AddMonths(-5);
        var payrolls = await db.BangLuongs.Where(x =>
                (x.Nam > trendStart.Year || (x.Nam == trendStart.Year && x.Thang >= trendStart.Month))
                && (x.Nam < nextMonth.Year || (x.Nam == nextMonth.Year && x.Thang < nextMonth.Month)))
            .OrderBy(x => x.Nam).ThenBy(x => x.Thang)
            .Select(x => new { x.Thang, x.Nam, x.TongTien, x.TrangThai })
            .ToListAsync(ct);
        var salaryTrend = Enumerable.Range(0, 6).Select(offset =>
        {
            var date = trendStart.AddMonths(offset);
            var payroll = payrolls.FirstOrDefault(x => x.Thang == date.Month && x.Nam == date.Year);
            return new { period = date.ToString("MM/yyyy"), total = payroll?.TongTien ?? 0m, status = payroll?.TrangThai ?? "Chưa tính" };
        }).ToList();

        return Ok(new
        {
            totalEmployees,
            presentToday = present,
            lateToday = late,
            earlyToday = early,
            onLeaveToday,
            pendingLeave,
            payrollCost,
            month = monthStart.ToString("yyyy-MM"),
            attendanceRate = totalEmployees == 0 ? 0 : Math.Round(present * 100m / totalEmployees, 2),
            departments,
            lateEmployees,
            expiringContracts,
            monthlyAttendance = new
            {
                onTime = monthlyOnTime,
                late = monthlyLate,
                leave = monthlyLeave,
                totalRecords = monthlyRows.Count,
                onTimeRate = monthlyCategoryTotal == 0 ? 0 : Math.Round(monthlyOnTime * 100m / monthlyCategoryTotal, 2),
                lateRate = monthlyCategoryTotal == 0 ? 0 : Math.Round(monthlyLate * 100m / monthlyCategoryTotal, 2),
                leaveRate = monthlyCategoryTotal == 0 ? 0 : Math.Round(monthlyLeave * 100m / monthlyCategoryTotal, 2)
            },
            salaryTrend
        });
    }
}
