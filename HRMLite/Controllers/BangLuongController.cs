using HRMLite.Data;
using HRMLite.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Controllers;

[Authorize(Roles = "HR,Admin")]
public class BangLuongController(ApplicationDbContext db, PayrollService payrollService) : Controller
{
    public async Task<IActionResult> Index() => View(await db.BangLuongs.OrderByDescending(x => x.Nam).ThenByDescending(x => x.Thang).ToListAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Calculate(int month, int year)
    {
        var result = await payrollService.CalculateAsync(month, year);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return result.PayrollId.HasValue
            ? RedirectToAction(nameof(Details), new { id = result.PayrollId })
            : RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Details(int id)
    {
        var payroll = await db.BangLuongs.Include(x => x.ChiTiets).ThenInclude(x => x.NhanVien).FirstOrDefaultAsync(x => x.Id == id);
        return payroll == null ? NotFound() : View(payroll);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await payrollService.ApproveAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }
}
