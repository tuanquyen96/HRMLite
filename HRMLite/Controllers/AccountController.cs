using HRMLite.Data;
using HRMLite.Models;
using HRMLite.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Controllers;

public class AccountController(
    ApplicationDbContext db,
    UserManager<AppUser> users,
    SignInManager<AppUser> signIn) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await users.FindByNameAsync(model.UserName) ?? await users.FindByEmailAsync(model.UserName);
        if (user == null || !user.IsActive)
        {
            ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");
            return View(model);
        }

        var result = await signIn.PasswordSignInAsync(user.UserName!, model.Password, model.RememberMe, true);
        if (result.Succeeded)
            return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl!) : RedirectToAction("Index", "Home");

        if (result.IsLockedOut)
            ModelState.AddModelError("", "Tài khoản tạm khóa do đăng nhập sai nhiều lần.");
        else
            ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");

        return View(model);
    }

    [HttpGet]
    public IActionResult Register()
    {
        return View(new RegisterEmployeeViewModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterEmployeeViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var employeeCode = model.MaNhanVien.Trim().ToUpper();
        var email = model.Email.Trim().ToUpper();
        var employee = await db.NhanViens.FirstOrDefaultAsync(x =>
            x.MaNhanVien.ToUpper() == employeeCode &&
            x.Email.ToUpper() == email &&
            !x.IsDeleted &&
            (x.TrangThai == "Đang làm" || x.TrangThai == "Thử việc"));

        if (employee == null)
        {
            ModelState.AddModelError("", "Không tìm thấy hồ sơ nhân viên phù hợp. Vui lòng kiểm tra mã nhân viên và email do HR cung cấp.");
            return View(model);
        }

        if (await users.Users.AnyAsync(x => x.NhanVienId == employee.Id))
        {
            ModelState.AddModelError("", "Nhân viên này đã được đăng ký tài khoản.");
            return View(model);
        }

        var employeeEmail = employee.Email.Trim();
        if (await users.FindByEmailAsync(employeeEmail) != null || await users.FindByNameAsync(employeeEmail) != null)
        {
            ModelState.AddModelError("", "Email này đã được sử dụng cho một tài khoản khác. Vui lòng liên hệ HR.");
            return View(model);
        }

        var user = new AppUser
        {
            UserName = employeeEmail,
            Email = employeeEmail,
            NhanVienId = employee.Id,
            IsActive = true
        };

        var createResult = await users.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
                ModelState.AddModelError("", error.Description);
            return View(model);
        }

        var roleResult = await users.AddToRoleAsync(user, "Employee");
        if (!roleResult.Succeeded)
        {
            await users.DeleteAsync(user);
            foreach (var error in roleResult.Errors)
                ModelState.AddModelError("", error.Description);
            return View(model);
        }

        TempData["Success"] = "Đăng ký tài khoản thành công. Bạn có thể đăng nhập bằng email và mật khẩu vừa tạo.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult Denied() => View();
}
