using HRMLite.Data;
using HRMLite.Models;
using HRMLite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Controllers;

[Authorize]
public class BangLuongController(
    ApplicationDbContext db,
    PayrollService payrollService,
    UserManager<AppUser> users,
    XlsxExportService excel) : Controller
{
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var query = db.BangLuongs.Include(x => x.ChiTiets).ThenInclude(x => x.NhanVien)
            .OrderByDescending(x => x.Nam).ThenByDescending(x => x.Thang).AsQueryable();
        if (!IsHr())
        {
            var user = await users.GetUserAsync(User);
            if (user?.NhanVienId == null) return Forbid();
            var employeeId = user.NhanVienId.Value;
            var rows = await query.Where(x => x.ChiTiets.Any(d => d.NhanVienId == employeeId)).ToListAsync(ct);
            foreach (var row in rows) row.ChiTiets = row.ChiTiets.Where(x => x.NhanVienId == employeeId).ToList();
            ViewBag.IsEmployee = true;
            return View(rows);
        }
        ViewBag.IsEmployee = false;
        return View(await query.ToListAsync(ct));
    }

    [Authorize(Roles = "HR,HRManager,Admin,Manager"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Calculate(int month, int year, int standardWorkDays = 22, CancellationToken ct = default)
    {
        var result = await payrollService.CalculateAsync(month, year, standardWorkDays, ct);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return result.PayrollId.HasValue
            ? RedirectToAction(nameof(Details), new { id = result.PayrollId })
            : RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id, CancellationToken ct)
    {
        var payroll = await db.BangLuongs.Include(x => x.ChiTiets).ThenInclude(x => x.NhanVien)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (payroll == null) return NotFound();
        if (!IsHr())
        {
            var user = await users.GetUserAsync(User);
            if (user?.NhanVienId == null) return Forbid();
            payroll.ChiTiets = payroll.ChiTiets.Where(x => x.NhanVienId == user.NhanVienId).ToList();
            if (payroll.ChiTiets.Count == 0) return NotFound();
            ViewBag.IsEmployee = true;
        }
        else ViewBag.IsEmployee = false;
        return View(payroll);
    }

    [Authorize(Roles = "HR,HRManager,Admin,Manager"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AdjustDetail(int payrollId, int detailId, decimal bonus, decimal extraDeduction, CancellationToken ct)
    {
        var result = await payrollService.AdjustDetailAsync(payrollId, detailId, bonus, extraDeduction, ct);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = payrollId });
    }

    [Authorize(Roles = "HR,HRManager,Admin,Manager"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id, CancellationToken ct)
    {
        var result = await payrollService.ApproveAsync(id, ct);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "HR,HRManager,Admin,Manager")]
    public async Task<IActionResult> ExportExcel(int id, CancellationToken ct)
    {
        var payroll = await db.BangLuongs.Include(x => x.ChiTiets).ThenInclude(x => x.NhanVien)
            .FirstOrDefaultAsync(x => x.Id == id, ct);
        if (payroll == null) return NotFound();
        var rows = payroll.ChiTiets.OrderBy(x => x.NhanVien!.MaNhanVien).Select(x => (IReadOnlyList<object?>)new object?[]
        {
            x.NhanVien?.MaNhanVien ?? "", x.NhanVien?.HoTen ?? "", x.NgayCongChuan, x.NgayCongThucTe,
            x.LuongCoBan, x.PhuCap, x.Thuong, x.OTAmount, x.BHXH, x.BHYT, x.BHTN,
            x.ThueTNCN, x.KhauTru, x.KhauTruBoSung, x.ThucLinh
        }).ToList();
        var bytes = excel.CreateWorkbook($"Luong {payroll.Thang}-{payroll.Nam}",
            new[] { "Mã nhân viên", "Họ tên", "Công chuẩn", "Công thực tế", "Lương theo công", "Phụ cấp", "Thưởng", "Tiền OT", "BHXH", "BHYT", "BHTN", "Thuế TNCN", "Khấu trừ", "Khấu trừ bổ sung", "Thực lĩnh" }, rows);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"BangLuong_{id}.xlsx");
    }

    private bool IsHr() => User.IsInRole("HR") || User.IsInRole("HRManager") || User.IsInRole("Admin") || User.IsInRole("Manager");
}
