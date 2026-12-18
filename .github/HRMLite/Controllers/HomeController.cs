using Microsoft.AspNetCore.Mvc; using Microsoft.EntityFrameworkCore; using HRMLite.Data;
namespace HRMLite.Controllers;
public class HomeController(ApplicationDbContext db):Controller
{
 public async Task<IActionResult> Index(){ViewBag.EmployeeCount=await db.NhanViens.CountAsync(x=>!x.IsDeleted);ViewBag.DepartmentCount=await db.PhongBans.CountAsync(x=>!x.IsDeleted);ViewBag.PositionCount=await db.ChucVus.CountAsync(x=>!x.IsDeleted);return View();}
 [Microsoft.AspNetCore.Authorization.Authorize(Roles = "HR,Admin")]
 public IActionResult Dashboard() => View();
}
