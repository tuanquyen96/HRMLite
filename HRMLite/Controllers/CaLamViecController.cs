using HRMLite.Data;
using HRMLite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Controllers;

[Authorize(Roles = "HR,HRManager,Admin,Manager")]
public class CaLamViecController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index() => View(await db.CaLamViecs.OrderBy(x => x.GioBatDau).ToListAsync());

    [HttpGet] public IActionResult Create() => View(new CaLamViec());
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CaLamViec model)
    {
        var shiftMinutes = (model.GioKetThuc - model.GioBatDau).TotalMinutes;
        if (shiftMinutes <= 0) ModelState.AddModelError("", "Giờ kết thúc phải sau giờ bắt đầu.");
        if (model.ThoiGianNghi < 0 || model.ThoiGianNghi >= shiftMinutes) ModelState.AddModelError(nameof(model.ThoiGianNghi), "Thời gian nghỉ phải nhỏ hơn tổng thời lượng ca.");
        if (model.ThoiGianCho < 0) ModelState.AddModelError(nameof(model.ThoiGianCho), "Thời gian cho phép không được âm.");
        if (!ModelState.IsValid) return View(model);
        db.CaLamViecs.Add(model); await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet] public async Task<IActionResult> Edit(int id)
    {
        var item = await db.CaLamViecs.FindAsync(id);
        return item == null ? NotFound() : View(item);
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CaLamViec model)
    {
        if (id != model.Id) return BadRequest();
        var shiftMinutes = (model.GioKetThuc - model.GioBatDau).TotalMinutes;
        if (shiftMinutes <= 0) ModelState.AddModelError("", "Giờ kết thúc phải sau giờ bắt đầu.");
        if (model.ThoiGianNghi < 0 || model.ThoiGianNghi >= shiftMinutes) ModelState.AddModelError(nameof(model.ThoiGianNghi), "Thời gian nghỉ phải nhỏ hơn tổng thời lượng ca.");
        if (model.ThoiGianCho < 0) ModelState.AddModelError(nameof(model.ThoiGianCho), "Thời gian cho phép không được âm.");
        if (!ModelState.IsValid) return View(model);
        db.CaLamViecs.Update(model); await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var item = await db.CaLamViecs.FindAsync(id);
        if (item == null) return NotFound();
        item.IsActive = !item.IsActive; await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
