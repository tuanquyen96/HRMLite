using HRMLite.Data;
using HRMLite.Models;
using HRMLite.ViewModels;
<<<<<<< HEAD
=======
using Microsoft.AspNetCore.Authorization;
>>>>>>> 1521a69 (Fix)
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Controllers;

public class AccountController(
    ApplicationDbContext db,
    UserManager<AppUser> users,
<<<<<<< HEAD
=======
    RoleManager<VaiTro> roles,
>>>>>>> 1521a69 (Fix)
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
<<<<<<< HEAD
        if (!ModelState.IsValid)
            return View(model);

=======
        if (!ModelState.IsValid) return View(model);
>>>>>>> 1521a69 (Fix)
        var user = await users.FindByNameAsync(model.UserName) ?? await users.FindByEmailAsync(model.UserName);
        if (user == null || !user.IsActive)
        {
            ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");
            return View(model);
        }

        var result = await signIn.PasswordSignInAsync(user.UserName!, model.Password, model.RememberMe, true);
        if (result.Succeeded)
            return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl!) : RedirectToAction("Index", "Home");
<<<<<<< HEAD

        if (result.IsLockedOut)
            ModelState.AddModelError("", "Tài khoản tạm khóa do đăng nhập sai nhiều lần.");
        else
            ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không đúng.");

=======
        ModelState.AddModelError("", result.IsLockedOut
            ? "Tài khoản tạm khóa do đăng nhập sai nhiều lần."
            : "Tên đăng nhập hoặc mật khẩu không đúng.");
>>>>>>> 1521a69 (Fix)
        return View(model);
    }

    [HttpGet]
<<<<<<< HEAD
    public IActionResult Register()
    {
        return View(new RegisterEmployeeViewModel());
    }
=======
    public IActionResult Register() => View(new RegisterEmployeeViewModel());
>>>>>>> 1521a69 (Fix)

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterEmployeeViewModel model)
    {
<<<<<<< HEAD
        if (!ModelState.IsValid)
            return View(model);

        var employeeCode = model.MaNhanVien.Trim().ToUpper();
        var email = model.Email.Trim().ToUpper();
        var employee = await db.NhanViens.FirstOrDefaultAsync(x =>
            x.MaNhanVien.ToUpper() == employeeCode &&
            x.Email.ToUpper() == email &&
            !x.IsDeleted &&
            (x.TrangThai == "Đang làm" || x.TrangThai == "Thử việc"));

=======
        if (!ModelState.IsValid) return View(model);
        var employeeCode = model.MaNhanVien.Trim().ToUpperInvariant();
        var email = model.Email.Trim().ToUpperInvariant();
        var employee = await db.NhanViens.FirstOrDefaultAsync(x =>
            x.MaNhanVien.ToUpper() == employeeCode && x.Email.ToUpper() == email && !x.IsDeleted
            && (x.TrangThai == "Đang làm" || x.TrangThai == "Thử việc"));
>>>>>>> 1521a69 (Fix)
        if (employee == null)
        {
            ModelState.AddModelError("", "Không tìm thấy hồ sơ nhân viên phù hợp. Vui lòng kiểm tra mã nhân viên và email do HR cung cấp.");
            return View(model);
        }
<<<<<<< HEAD

=======
>>>>>>> 1521a69 (Fix)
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

<<<<<<< HEAD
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

=======
        var user = new AppUser { UserName = employeeEmail, Email = employeeEmail, NhanVienId = employee.Id, IsActive = true };
        var createResult = await users.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors) ModelState.AddModelError("", error.Description);
            return View(model);
        }
>>>>>>> 1521a69 (Fix)
        var roleResult = await users.AddToRoleAsync(user, "Employee");
        if (!roleResult.Succeeded)
        {
            await users.DeleteAsync(user);
<<<<<<< HEAD
            foreach (var error in roleResult.Errors)
                ModelState.AddModelError("", error.Description);
            return View(model);
        }

=======
            foreach (var error in roleResult.Errors) ModelState.AddModelError("", error.Description);
            return View(model);
        }
>>>>>>> 1521a69 (Fix)
        TempData["Success"] = "Đăng ký tài khoản thành công. Bạn có thể đăng nhập bằng email và mật khẩu vừa tạo.";
        return RedirectToAction(nameof(Login));
    }

<<<<<<< HEAD
=======
    [Authorize, HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = await users.GetUserAsync(User);
        if (user == null) return Challenge();
        var result = await users.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors) ModelState.AddModelError("", error.Description);
            return View(model);
        }
        await signIn.RefreshSignInAsync(user);
        TempData["Success"] = "Đổi mật khẩu thành công.";
        return RedirectToAction("Index", "Home");
    }

    [Authorize(Roles = "Admin"), HttpGet]
    public async Task<IActionResult> Manage()
    {
        var accountRows = new List<ManagedAccountRow>();
        var allUsers = await users.Users.Include(x => x.NhanVien).OrderBy(x => x.Email).ToListAsync();
        foreach (var user in allUsers)
        {
            var userRoles = await users.GetRolesAsync(user);
            accountRows.Add(new ManagedAccountRow(user.Id, user.Email ?? user.UserName ?? "", string.Join(", ", userRoles),
                user.NhanVien?.MaNhanVien, user.NhanVien?.HoTen, user.IsActive));
        }
        ViewBag.Accounts = accountRows;
        ViewBag.Employees = await db.NhanViens.Where(x => !x.IsDeleted && x.TrangThai != "Thôi việc")
            .OrderBy(x => x.MaNhanVien).ToListAsync();
        return View(new ManagedAccountViewModel());
    }

    [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateManaged(ManagedAccountViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Thông tin tài khoản chưa hợp lệ.";
            return RedirectToAction(nameof(Manage));
        }
        var role = model.Role.Trim();
        if (role is not ("Admin" or "HRManager" or "HR" or "Employee" or "Manager"))
        {
            TempData["Error"] = "Vai trò không hợp lệ.";
            return RedirectToAction(nameof(Manage));
        }
        if (!await roles.RoleExistsAsync(role))
            await roles.CreateAsync(new VaiTro { Name = role, NormalizedName = role.ToUpperInvariant() });

        int? employeeId = model.NhanVienId;
        if (role == "Employee")
        {
            if (employeeId == null || !await db.NhanViens.AnyAsync(x => x.Id == employeeId && !x.IsDeleted && (x.TrangThai == "Đang làm" || x.TrangThai == "Thử việc")))
            {
                TempData["Error"] = "Tài khoản nhân viên cần liên kết một hồ sơ nhân viên hợp lệ.";
                return RedirectToAction(nameof(Manage));
            }
            if (await users.Users.AnyAsync(x => x.NhanVienId == employeeId))
            {
                TempData["Error"] = "Hồ sơ nhân viên đã được liên kết với tài khoản khác.";
                return RedirectToAction(nameof(Manage));
            }
        }
        if (await users.FindByEmailAsync(model.Email.Trim()) != null)
        {
            TempData["Error"] = "Email đã được sử dụng.";
            return RedirectToAction(nameof(Manage));
        }

        var user = new AppUser
        {
            UserName = model.Email.Trim(), Email = model.Email.Trim(),
            NhanVienId = role == "Employee" ? employeeId : null,
            IsActive = true, EmailConfirmed = true
        };
        var created = await users.CreateAsync(user, model.Password);
        if (!created.Succeeded)
        {
            TempData["Error"] = string.Join(" ", created.Errors.Select(x => x.Description));
            return RedirectToAction(nameof(Manage));
        }
        var assigned = await users.AddToRoleAsync(user, role);
        if (!assigned.Succeeded)
        {
            await users.DeleteAsync(user);
            TempData["Error"] = string.Join(" ", assigned.Errors.Select(x => x.Description));
            return RedirectToAction(nameof(Manage));
        }
        TempData["Success"] = "Đã tạo tài khoản và phân quyền.";
        return RedirectToAction(nameof(Manage));
    }

    [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateRole(int id, string role, int? employeeId)
    {
        var user = await users.Users.FirstOrDefaultAsync(x => x.Id == id);
        if (user == null) return NotFound();
        if (user.Id == int.Parse(users.GetUserId(User) ?? "0"))
        {
            TempData["Error"] = "Không thể tự thay đổi vai trò của tài khoản đang đăng nhập.";
            return RedirectToAction(nameof(Manage));
        }

        if (role is not ("Employee" or "HRManager" or "Admin"))
        {
            TempData["Error"] = "Vai trò không hợp lệ.";
            return RedirectToAction(nameof(Manage));
        }

        if (role == "Employee")
        {
            if (!employeeId.HasValue || !await db.NhanViens.AnyAsync(x => x.Id == employeeId.Value && !x.IsDeleted && x.TrangThai != "Thôi việc"))
            {
                TempData["Error"] = "Tài khoản Employee phải được liên kết với hồ sơ nhân viên đang hoạt động.";
                return RedirectToAction(nameof(Manage));
            }
            if (await users.Users.AnyAsync(x => x.Id != id && x.NhanVienId == employeeId.Value))
            {
                TempData["Error"] = "Hồ sơ nhân viên đã được liên kết với tài khoản khác.";
                return RedirectToAction(nameof(Manage));
            }
        }
        else
        {
            employeeId = null;
        }

        if (!await roles.RoleExistsAsync(role))
            await roles.CreateAsync(new VaiTro { Name = role, NormalizedName = role.ToUpperInvariant() });

        var previousEmployeeId = user.NhanVienId;
        var currentRoles = await users.GetRolesAsync(user);
        var removed = await users.RemoveFromRolesAsync(user, currentRoles);
        if (!removed.Succeeded)
        {
            TempData["Error"] = string.Join(" ", removed.Errors.Select(x => x.Description));
            return RedirectToAction(nameof(Manage));
        }

        user.NhanVienId = employeeId;
        var updated = await users.UpdateAsync(user);
        var assigned = updated.Succeeded ? await users.AddToRoleAsync(user, role) : updated;
        if (!assigned.Succeeded)
        {
            user.NhanVienId = previousEmployeeId;
            await users.UpdateAsync(user);
            if (currentRoles.Count > 0) await users.AddToRolesAsync(user, currentRoles);
            TempData["Error"] = string.Join(" ", assigned.Errors.Select(x => x.Description));
            return RedirectToAction(nameof(Manage));
        }

        TempData["Success"] = "Đã cập nhật vai trò và liên kết hồ sơ tài khoản.";
        return RedirectToAction(nameof(Manage));
    }

    [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleAccount(int id)
    {
        var user = await users.Users.FirstOrDefaultAsync(x => x.Id == id);
        if (user == null) return NotFound();
        if (user.Id == int.Parse(users.GetUserId(User) ?? "0"))
        {
            TempData["Error"] = "Không thể tự khóa tài khoản đang đăng nhập.";
            return RedirectToAction(nameof(Manage));
        }
        user.IsActive = !user.IsActive;
        await users.UpdateAsync(user);
        TempData["Success"] = user.IsActive ? "Đã kích hoạt tài khoản." : "Đã khóa tài khoản.";
        return RedirectToAction(nameof(Manage));
    }

>>>>>>> 1521a69 (Fix)
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult Denied() => View();
}
