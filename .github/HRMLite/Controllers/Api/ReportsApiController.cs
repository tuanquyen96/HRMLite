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
        var totalEmployees = await db.NhanViens.CountAsync(
            x => !x.IsDeleted && x.TrangThai == "Đang làm", ct);

        var todayRows = await db.BangCongs
            .Where(x => x.Ngay >= today && x.Ngay < today.AddDays(1))
            .ToListAsync(ct);

        var present = todayRows.Count(x =>
            x.TrangThai == "Đúng giờ" ||
            x.TrangThai == "Đi trễ" ||
            x.TrangThai == "Về sớm" ||
            x.TrangThai == "Đi trễ/Về sớm");

        var late = todayRows.Count(x => x.TrangThai.Contains("Đi trễ"));
        var early = todayRows.Count(x => x.TrangThai.Contains("Về sớm"));
        var pendingLeave = await db.NghiPheps.CountAsync(x => x.TrangThai == "Pending", ct);
        var onLeaveToday = await db.NghiPheps.CountAsync(x =>
            x.TrangThai == "Approved" &&
            x.LoaiNghi.Contains("phép") &&
            x.TuNgay <= today &&
            x.DenNgay >= today, ct);

        var payrollCost = await db.BangLuongs
            .Where(x => x.Thang == today.Month && x.Nam == today.Year)
            .Select(x => (decimal?)x.TongTien)
            .FirstOrDefaultAsync(ct) ?? 0m;

        var departments = await db.PhongBans
            .Where(d => !d.IsDeleted)
            .Select(d => new
            {
                d.TenPhongBan,
                Employees = d.NhanViens.Count(e =>
                    !e.IsDeleted && e.TrangThai == "Đang làm")
            })
            .ToListAsync(ct);

        var lateEmployees = await db.BangCongs
            .Include(x => x.NhanVien)
            .Where(x => x.Ngay >= today && x.Ngay < today.AddDays(1) &&
                x.TrangThai.Contains("Đi trễ"))
            .Select(x => new
            {
                x.NhanVien!.MaNhanVien,
                x.NhanVien.HoTen,
                x.TrangThai
            })
            .ToListAsync(ct);

        var expiringContracts = await db.HopDongs
            .Include(x => x.NhanVien)
            .Where(x => x.NgayKetThuc != null &&
                x.NgayKetThuc >= today &&
                x.NgayKetThuc <= today.AddDays(30))
            .Select(x => new
            {
                EmployeeName = x.NhanVien!.HoTen,
                x.SoHopDong,
                x.NgayKetThuc
            })
            .ToListAsync(ct);

        var firstMonth = new DateTime(today.Year, today.Month, 1).AddMonths(-5);
        var monthLabels = Enumerable.Range(0, 6)
            .Select(i => firstMonth.AddMonths(i))
            .ToList();

        var attendanceRows = await db.BangCongs
            .Include(x => x.ChiTiet)
            .Where(x => x.Ngay >= firstMonth && x.Ngay < monthStart.AddMonths(1))
            .Select(x => new
            {
                x.Ngay,
                HasCheckIn = x.ChiTiet != null && x.ChiTiet.CheckIn != null
            })
            .ToListAsync(ct);

        var scheduleRows = await db.LichLamViecs
            .Where(x => x.NgayLam >= firstMonth && x.NgayLam < monthStart.AddMonths(1))
            .Select(x => x.NgayLam)
            .ToListAsync(ct);

        var payrollRows = await db.BangLuongs
            .Where(x => x.Nam * 100 + x.Thang >= firstMonth.Year * 100 + firstMonth.Month &&
                x.Nam * 100 + x.Thang <= today.Year * 100 + today.Month)
            .Select(x => new { x.Thang, x.Nam, x.TongTien })
            .ToListAsync(ct);

        var attendanceTrend = monthLabels.Select(month =>
        {
            var nextMonth = month.AddMonths(1);
            var planned = scheduleRows.Count(x => x >= month && x < nextMonth);
            var attended = attendanceRows.Count(x =>
                x.Ngay >= month && x.Ngay < nextMonth && x.HasCheckIn);

            return new
            {
                Month = month.ToString("MM/yyyy"),
                Rate = planned == 0 ? 0 : Math.Round(attended * 100m / planned, 2),
                PlannedDays = planned,
                AttendedDays = attended
            };
        }).ToList();

        var payrollTrend = monthLabels.Select(month => new
        {
            Month = month.ToString("MM/yyyy"),
            Total = payrollRows
                .Where(x => x.Thang == month.Month && x.Nam == month.Year)
                .Select(x => x.TongTien)
                .FirstOrDefault()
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
            attendanceTrend,
            payrollTrend
        });
    }
}
