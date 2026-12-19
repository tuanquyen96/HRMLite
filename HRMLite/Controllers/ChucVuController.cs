using HRMLite.Data;using HRMLite.Models;using Microsoft.AspNetCore.Authorization;using Microsoft.AspNetCore.Mvc;using Microsoft.EntityFrameworkCore;
namespace HRMLite.Controllers;
[Authorize(Roles="HR,HRManager,Admin,Manager")] public class ChucVuController(ApplicationDbContext db):Controller{
 public async Task<IActionResult> Index()=>View(await db.ChucVus.Where(x=>!x.IsDeleted).OrderBy(x=>x.MaChucVu).ToListAsync());
 [HttpGet] public IActionResult Create()=>View(new ChucVu());
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Create(ChucVu m){if(await db.ChucVus.AnyAsync(x=>x.MaChucVu==m.MaChucVu&&!x.IsDeleted))ModelState.AddModelError(nameof(m.MaChucVu),"Mã chức vụ đã tồn tại.");if(m.LuongCoBan<0||m.LuongDongBaoHiem<0||m.PhuCapChucVu<0)ModelState.AddModelError("","Lương và phụ cấp không được âm.");if(!ModelState.IsValid)return View(m);db.Add(m);await db.SaveChangesAsync();return RedirectToAction(nameof(Index));}
 [HttpGet] public async Task<IActionResult> Edit(int id){var m=await db.ChucVus.FindAsync(id);return m==null?NotFound():View(m);}
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Edit(int id,ChucVu m){if(id!=m.Id)return BadRequest();if(m.LuongCoBan<0||m.LuongDongBaoHiem<0||m.PhuCapChucVu<0)ModelState.AddModelError("","Lương và phụ cấp không được âm.");if(!ModelState.IsValid)return View(m);db.Update(m);await db.SaveChangesAsync();return RedirectToAction(nameof(Index));}
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Delete(int id){var m=await db.ChucVus.FindAsync(id);if(m==null)return NotFound();m.IsDeleted=true;await db.SaveChangesAsync();return RedirectToAction(nameof(Index));}
}
