using HRMLite.Models; using HRMLite.ViewModels; using Microsoft.AspNetCore.Identity; using Microsoft.AspNetCore.Mvc;
namespace HRMLite.Controllers;
public class AccountController(UserManager<AppUser> users,SignInManager<AppUser> signIn):Controller
{
 [HttpGet] public IActionResult Login(string? returnUrl=null){ViewBag.ReturnUrl=returnUrl;return View();}
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Login(LoginViewModel model,string? returnUrl=null){if(!ModelState.IsValid)return View(model);var user=await users.FindByNameAsync(model.UserName)??await users.FindByEmailAsync(model.UserName);if(user==null||!user.IsActive){ModelState.AddModelError("","Tên đăng nhập hoặc mật khẩu không đúng.");return View(model);}var result=await signIn.PasswordSignInAsync(user.UserName!,model.Password,model.RememberMe,true);if(result.Succeeded)return Url.IsLocalUrl(returnUrl)?Redirect(returnUrl!):RedirectToAction("Index","Home");if(result.IsLockedOut)ModelState.AddModelError("","Tài khoản tạm khóa do đăng nhập sai nhiều lần.");else ModelState.AddModelError("","Tên đăng nhập hoặc mật khẩu không đúng.");return View(model);}
 [HttpPost,ValidateAntiForgeryToken] public async Task<IActionResult> Logout(){await signIn.SignOutAsync();return RedirectToAction("Index","Home");}
 public IActionResult Denied()=>View();
}
