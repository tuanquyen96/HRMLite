using System.ComponentModel.DataAnnotations;

namespace HRMLite.ViewModels;

public class RegisterEmployeeViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập mã nhân viên.")]
    [StringLength(20, ErrorMessage = "Mã nhân viên không được vượt quá 20 ký tự.")]
    [Display(Name = "Mã nhân viên")]
    public string MaNhanVien { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không đúng định dạng.")]
    [StringLength(150)]
    [Display(Name = "Email đã đăng ký với HR")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Mật khẩu phải có ít nhất 8 ký tự.")]
    [DataType(DataType.Password)]
    [Display(Name = "Mật khẩu")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
    [Display(Name = "Xác nhận mật khẩu")]
    public string ConfirmPassword { get; set; } = "";
}
