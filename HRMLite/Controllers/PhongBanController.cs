using HRMLite.Data;using HRMLite.Models;using Microsoft.AspNetCore.Authorization;using Microsoft.AspNetCore.Mvc;using Microsoft.EntityFrameworkCore;
namespace HRMLite.Controllers;
[Authorize(Roles="HR,HRManager,Admin,Manager")] public class PhongBanController(ApplicationDbContext db):Controller{
 public async Task<IActionResult> Index()=>View(await db.PhongBans.Where(x=>!x.IsDeleted).OrderBy(x=>x.MaPhongBan).ToListAsync());
 [HttpGet] public IActionResult Create()=>View(new PhongBan());
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Create(PhongBan m){if(await db.PhongBans.AnyAsync(x=>x.MaPhongBan==m.MaPhongBan&&!x.IsDeleted))ModelState.AddModelError(nameof(m.MaPhongBan),"Mã phòng ban đã tồn tại.");if(!ModelState.IsValid)return View(m);db.Add(m);await db.SaveChangesAsync();return RedirectToAction(nameof(Index));}
 [HttpGet] public async Task<IActionResult> Edit(int id){var m=await db.PhongBans.FindAsync(id);return m==null?NotFound():View(m);}
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Edit(int id,PhongBan m){if(id!=m.Id)return BadRequest();if(!ModelState.IsValid)return View(m);db.Update(m);await db.SaveChangesAsync();return RedirectToAction(nameof(Index));}
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Delete(int id){var m=await db.PhongBans.FindAsync(id);if(m==null)return NotFound();m.IsDeleted=true;await db.SaveChangesAsync();return RedirectToAction(nameof(Index));}
}
