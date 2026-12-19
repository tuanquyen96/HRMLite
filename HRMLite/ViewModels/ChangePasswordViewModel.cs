using System.ComponentModel.DataAnnotations;

namespace HRMLite.ViewModels;

public class ChangePasswordViewModel
{
    [Required, DataType(DataType.Password)]
    [Display(Name = "Mật khẩu hiện tại")]
    public string CurrentPassword { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
    [Display(Name = "Mật khẩu mới")]
    public string NewPassword { get; set; } = "";

    [Required, DataType(DataType.Password), Compare(nameof(NewPassword))]
    [Display(Name = "Xác nhận mật khẩu mới")]
    public string ConfirmPassword { get; set; } = "";
}

public class ManagedAccountViewModel
{
    [Required, EmailAddress, StringLength(150)]
    [Display(Name = "Email đăng nhập")]
    public string Email { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)]
    [Display(Name = "Mật khẩu")]
    public string Password { get; set; } = "";

    [Required]
    [Display(Name = "Vai trò")]
    public string Role { get; set; } = "Employee";

    [Display(Name = "Hồ sơ nhân viên")]
    public int? NhanVienId { get; set; }
}

public record ManagedAccountRow(int Id, string Email, string Role, string? EmployeeCode, string? EmployeeName, bool IsActive);
