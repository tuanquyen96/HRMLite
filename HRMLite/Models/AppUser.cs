using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
namespace HRMLite.Models;
public class AppUser : IdentityUser<int>
{
    public int? NhanVienId { get; set; }
    public NhanVien? NhanVien { get; set; }
    public bool IsActive { get; set; } = true;
}
public class VaiTro : IdentityRole<int> { }
