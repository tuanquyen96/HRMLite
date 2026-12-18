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


    [HttpGet]
    public async Task<IActionResult> ExportExcel(int id, CancellationToken ct)
    {
        var payroll = await db.BangLuongs
            .AsNoTracking()
            .Include(x => x.ChiTiets)
            .ThenInclude(x => x.NhanVien)
            .FirstOrDefaultAsync(x => x.Id == id, ct);

        if (payroll == null)
            return NotFound();

        static string Csv(string? value)
        {
            var safe = (value ?? "").Replace("\"", "\"\"");
            return $"\"{safe}\"";
        }

        var lines = new List<string>
        {
            string.Join(",", new[]
            {
                "Ma nhan vien", "Ho ten", "Cong chuan", "Cong thuc te",
                "Luong theo cong", "Phu cap", "OT", "BHXH", "BHYT",
                "Thue TNCN", "Khau tru khac", "Thuc linh"
            })
        };

        foreach (var item in payroll.ChiTiets.OrderBy(x => x.NhanVien!.MaNhanVien))
        {
            lines.Add(string.Join(",", new[]
            {
                Csv(item.NhanVien?.MaNhanVien),
                Csv(item.NhanVien?.HoTen),
                item.NgayCongChuan.ToString(System.Globalization.CultureInfo.InvariantCulture),
                item.NgayCongThucTe.ToString(System.Globalization.CultureInfo.InvariantCulture),
                item.LuongCoBan.ToString(System.Globalization.CultureInfo.InvariantCulture),
                item.PhuCap.ToString(System.Globalization.CultureInfo.InvariantCulture),
                item.OTAmount.ToString(System.Globalization.CultureInfo.InvariantCulture),
                item.BHXH.ToString(System.Globalization.CultureInfo.InvariantCulture),
                item.BHYT.ToString(System.Globalization.CultureInfo.InvariantCulture),
                item.ThueTNCN.ToString(System.Globalization.CultureInfo.InvariantCulture),
                item.KhauTru.ToString(System.Globalization.CultureInfo.InvariantCulture),
                item.ThucLinh.ToString(System.Globalization.CultureInfo.InvariantCulture)
            }));
        }

        var content = "\uFEFF" + string.Join(Environment.NewLine, lines);
        var bytes = System.Text.Encoding.UTF8.GetBytes(content);
        return File(bytes, "text/csv; charset=utf-8",
            $"BangLuong_{payroll.Thang}_{payroll.Nam}.csv");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(int id)
    {
        var result = await payrollService.ApproveAsync(id);
        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }
}
