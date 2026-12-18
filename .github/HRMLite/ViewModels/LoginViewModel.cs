using System.ComponentModel.DataAnnotations;
namespace HRMLite.ViewModels;
public class LoginViewModel { [Required,Display(Name="Email hoặc tên đăng nhập")] public string UserName {get;set;}=""; [Required,DataType(DataType.Password),Display(Name="Mật khẩu")] public string Password {get;set;}=""; [Display(Name="Ghi nhớ đăng nhập")] public bool RememberMe {get;set;} }
