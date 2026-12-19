using HRMLite.Data;
using HRMLite.Models;
using HRMLite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Controllers.Api;

[ApiController, AutoValidateAntiforgeryToken, Route("api/attendance"), Authorize]
public class AttendanceApiController(AttendanceService service, UserManager<AppUser> users, ApplicationDbContext db) : ControllerBase
{
    [HttpGet("today")]
    public async Task<IActionResult> Today(CancellationToken ct)
    {
        var employeeId = await GetEmployeeId();
        if (employeeId == null) return Forbid();
        var now = DateTime.Now;
        var schedule = await db.LichLamViecs.Include(x => x.CaLamViec)
            .FirstOrDefaultAsync(x => x.NhanVienId == employeeId && x.NgayLam >= now.Date && x.NgayLam < now.Date.AddDays(1), ct);
        var attendance = await db.BangCongs.Include(x => x.ChiTiet)
            .FirstOrDefaultAsync(x => x.NhanVienId == employeeId && x.Ngay >= now.Date && x.Ngay < now.Date.AddDays(1), ct);
        var employee = await db.NhanViens.Where(x => x.Id == employeeId)
            .Select(x => new { x.MaNhanVien, x.HoTen }).FirstOrDefaultAsync(ct);

        return Ok(new
        {
            serverTime = now,
            employee,
            shift = schedule?.CaLamViec == null ? null : new
            {
                schedule.CaLamViec.TenCa,
                start = schedule.CaLamViec.GioBatDau.ToString(@"hh\:mm"),
                end = schedule.CaLamViec.GioKetThuc.ToString(@"hh\:mm"),
                breakMinutes = schedule.CaLamViec.ThoiGianNghi,
                lateGraceMinutes = schedule.CaLamViec.ThoiGianCho
            },
            checkIn = attendance?.ChiTiet?.CheckIn,
            checkOut = attendance?.ChiTiet?.CheckOut,
            lateMinutes = attendance?.ChiTiet?.PhutDiTre ?? 0,
            earlyLeaveMinutes = attendance?.ChiTiet?.PhutVeSom ?? 0,
            workingUnits = attendance?.ChiTiet?.CongThucTe ?? 0m,
            status = attendance?.TrangThai ?? "Chưa chấm công"
        });
    }

    [HttpGet("monthly")]
    [HttpGet("~/api/timesheet/monthly")]
    public async Task<IActionResult> Monthly(int? month, int? year, int? departmentId, CancellationToken ct)
    {
        var selectedMonth = month ?? DateTime.Today.Month;
        var selectedYear = year ?? DateTime.Today.Year;
        if (selectedMonth is < 1 or > 12 || selectedYear is < 2000 or > 2100)
            return BadRequest(new { message = "Tháng hoặc năm không hợp lệ." });

        var user = await users.GetUserAsync(User);
        if (user == null) return Unauthorized();
        var isHr = User.IsInRole("HR") || User.IsInRole("HRManager") || User.IsInRole("Admin") || User.IsInRole("Manager");
        if (!isHr && user.NhanVienId == null) return Forbid();

        var start = new DateTime(selectedYear, selectedMonth, 1);
        var end = start.AddMonths(1);
        var employeeQuery = db.NhanViens.Include(x => x.PhongBan).Where(x => !x.IsDeleted && (x.TrangThai == "Đang làm" || x.TrangThai == "Thử việc"));
        if (!isHr) employeeQuery = employeeQuery.Where(x => x.Id == user.NhanVienId);
        if (departmentId.HasValue && isHr) employeeQuery = employeeQuery.Where(x => x.PhongBanId == departmentId.Value);
        var employees = await employeeQuery.OrderBy(x => x.MaNhanVien).ToListAsync(ct);
        var employeeIds = employees.Select(x => x.Id).ToArray();
        var attendance = await db.BangCongs.Include(x => x.ChiTiet)
            .Where(x => employeeIds.Contains(x.NhanVienId) && x.Ngay >= start && x.Ngay < end).ToListAsync(ct);
        var approvedLeaves = await db.NghiPheps
            .Where(x => employeeIds.Contains(x.NhanVienId) && x.TrangThai == "Approved"
                && x.LoaiNghi.Contains("phép") && x.TuNgay < end && x.DenNgay >= start)
            .ToListAsync(ct);
        var attendanceLookup = attendance.ToDictionary(x => (x.NhanVienId, x.Ngay.Date));
        var schedules = await db.LichLamViecs.Include(x => x.CaLamViec)
            .Where(x => employeeIds.Contains(x.NhanVienId) && x.NgayLam >= start && x.NgayLam < end)
            .ToListAsync(ct);
        var scheduleLookup = schedules.ToDictionary(x => (x.NhanVienId, x.NgayLam.Date), x => x.CaLamViec);
        var daysInMonth = DateTime.DaysInMonth(selectedYear, selectedMonth);

        var items = employees.Select(employee => new
        {
            employeeId = employee.Id,
            employeeCode = employee.MaNhanVien,
            employeeName = employee.HoTen,
            department = employee.PhongBan?.TenPhongBan ?? "Chưa phân phòng",
            days = Enumerable.Range(1, daysInMonth).Select(dayNumber =>
            {
                var date = new DateTime(selectedYear, selectedMonth, dayNumber);
                if (attendanceLookup.TryGetValue((employee.Id, date), out var row))
                {
                    var units = row.ChiTiet?.CongThucTe ?? 0m;
                    if (units <= 0m && row.ChiTiet?.CheckIn != null && row.ChiTiet.CheckOut != null)
                    {
                        var shift = scheduleLookup.GetValueOrDefault((employee.Id, date));
                        var expectedHours = shift == null ? 8m
                            : Math.Max(1m, (decimal)(shift.GioKetThuc - shift.GioBatDau).TotalHours - shift.ThoiGianNghi / 60m);
                        var breakHours = shift?.ThoiGianNghi / 60m ?? 0m;
                        var workedHours = row.ChiTiet.SoGio > 0m ? row.ChiTiet.SoGio
                            : Math.Max(0m, (decimal)(row.ChiTiet.CheckOut.Value - row.ChiTiet.CheckIn.Value).TotalHours - breakHours);
                        units = workedHours >= expectedHours * 0.75m ? 1m
                            : workedHours >= expectedHours * 0.35m ? 0.5m : 0m;
                    }
                    return new
                    {
                        date,
                        status = row.TrangThai,
                        workingUnits = units,
                        lateMinutes = row.ChiTiet?.PhutDiTre ?? 0,
                        earlyLeaveMinutes = row.ChiTiet?.PhutVeSom ?? 0,
                        checkIn = row.ChiTiet?.CheckIn,
                        checkOut = row.ChiTiet?.CheckOut
                    };
                }

                var leave = approvedLeaves.Any(x => x.NhanVienId == employee.Id && x.TuNgay.Date <= date && x.DenNgay.Date >= date);
                return new { date, status = leave ? "Nghỉ phép" : "—", workingUnits = 0m, lateMinutes = 0, earlyLeaveMinutes = 0, checkIn = (DateTime?)null, checkOut = (DateTime?)null };
            }).ToList()
        }).ToList();

        return Ok(new { month = selectedMonth, year = selectedYear, daysInMonth, items });
    }

    [HttpPost("checkin")]
    public async Task<IActionResult> CheckIn(CancellationToken ct)
    {
        var employeeId = await GetEmployeeId();
        if (employeeId == null) return Forbid();
        var result = await service.CheckInAsync(employeeId.Value, DateTime.Now, ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    [HttpPost("checkout")]
    public async Task<IActionResult> CheckOut(CancellationToken ct)
    {
        var employeeId = await GetEmployeeId();
        if (employeeId == null) return Forbid();
        var result = await service.CheckOutAsync(employeeId.Value, DateTime.Now, ct);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    private async Task<int?> GetEmployeeId()
    {
        var user = await users.GetUserAsync(User);
        return user?.NhanVienId;
    }
}
