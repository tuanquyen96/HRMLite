using HRMLite.Data;
using HRMLite.Models;
using HRMLite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Controllers;

[Authorize]
public class ChamCongController(ApplicationDbContext db, AttendanceService attendance, UserManager<AppUser> users, XlsxExportService excel) : Controller
{
    public async Task<IActionResult> Index(DateTime? date)
    {
        var day = (date ?? DateTime.Today).Date;
        ViewBag.Date = day.ToString("yyyy-MM-dd");
        var query = db.BangCongs.Include(x => x.NhanVien).Include(x => x.ChiTiet).Where(x => x.Ngay == day);
        if (!User.IsInRole("HR") && !User.IsInRole("HRManager") && !User.IsInRole("Admin") && !User.IsInRole("Manager"))
        {
            var user = await users.GetUserAsync(User);
            if (user?.NhanVienId == null) return Forbid();
            query = query.Where(x => x.NhanVienId == user.NhanVienId);
        }
        return View(await query.OrderBy(x => x.NhanVien!.MaNhanVien).ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> ExportExcel(int? month, int? year, int? departmentId, CancellationToken ct)
    {
        var selectedMonth = month ?? DateTime.Today.Month;
        var selectedYear = year ?? DateTime.Today.Year;
        if (selectedMonth is < 1 or > 12 || selectedYear is < 2000 or > 2100) return BadRequest();
        var start = new DateTime(selectedYear, selectedMonth, 1);
        var end = start.AddMonths(1);
        var query = db.BangCongs.Include(x => x.NhanVien).Include(x => x.ChiTiet)
            .Where(x => x.Ngay >= start && x.Ngay < end).AsQueryable();
        var isHr = User.IsInRole("HR") || User.IsInRole("HRManager") || User.IsInRole("Admin") || User.IsInRole("Manager");
        if (!isHr)
        {
            var user = await users.GetUserAsync(User);
            if (user?.NhanVienId == null) return Forbid();
            query = query.Where(x => x.NhanVienId == user.NhanVienId);
        }
        else if (departmentId.HasValue)
        {
            query = query.Where(x => x.NhanVien!.PhongBanId == departmentId.Value);
        }
        var records = await query.OrderBy(x => x.NhanVien!.MaNhanVien).ThenBy(x => x.Ngay).ToListAsync(ct);
        var rows = records.Select(x => (IReadOnlyList<object?>)new object?[]
        {
            x.NhanVien?.MaNhanVien ?? "", x.NhanVien?.HoTen ?? "", x.Ngay.ToString("dd/MM/yyyy"),
            x.ChiTiet?.CheckIn?.ToString("HH:mm:ss") ?? "", x.ChiTiet?.CheckOut?.ToString("HH:mm:ss") ?? "",
            x.ChiTiet?.PhutDiTre ?? 0, x.ChiTiet?.PhutVeSom ?? 0, x.ChiTiet?.CongThucTe ?? 0m,
            x.ChiTiet?.SoGio ?? 0m, x.TrangThai
        }).ToList();
        var bytes = excel.CreateWorkbook($"Cong {selectedMonth}-{selectedYear}",
            new[] { "Mã nhân viên", "Họ tên", "Ngày làm", "Check-in", "Check-out", "Phút đi trễ", "Phút về sớm", "Công thực tế", "Số giờ", "Trạng thái" }, rows);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"BangCong_{selectedYear}_{selectedMonth:00}.xlsx");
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
