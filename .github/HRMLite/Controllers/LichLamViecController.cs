using HRMLite.Data;
using HRMLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Controllers;

[Authorize(Roles = "HR,Admin,Manager")]
public class LichLamViecController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index(DateTime? date)
    {
        var day = (date ?? DateTime.Today).Date;
        ViewBag.Date = day.ToString("yyyy-MM-dd");
        return View(await db.LichLamViecs.Include(x => x.NhanVien).Include(x => x.CaLamViec)
            .Where(x => x.NgayLam == day).OrderBy(x => x.NhanVien!.MaNhanVien).ToListAsync());
    }

    [HttpGet] public async Task<IActionResult> Create()
    {
        await LoadLists();
        return View(new LichLamViec { NgayLam = DateTime.Today });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LichLamViec model)
    {
        if (await db.LichLamViecs.AnyAsync(x => x.NhanVienId == model.NhanVienId && x.NgayLam == model.NgayLam.Date))
            ModelState.AddModelError("", "Nhân viên đã có lịch làm việc trong ngày này.");
        if (!ModelState.IsValid) { await LoadLists(); return View(model); }
        model.NgayLam = model.NgayLam.Date;
        db.LichLamViecs.Add(model);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { date = model.NgayLam.ToString("yyyy-MM-dd") });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await db.LichLamViecs.FindAsync(id);
        if (item == null) return NotFound();
        var date = item.NgayLam;
        db.LichLamViecs.Remove(item);
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { date = date.ToString("yyyy-MM-dd") });
    }

    private async Task LoadLists()
    {
        ViewBag.Employees = new SelectList(await db.NhanViens.Where(x => !x.IsDeleted && x.TrangThai == "Đang làm").OrderBy(x => x.HoTen).ToListAsync(), "Id", "HoTen");
        ViewBag.Shifts = new SelectList(await db.CaLamViecs.Where(x => x.IsActive).OrderBy(x => x.GioBatDau).ToListAsync(), "Id", "TenCa");
    }
}
