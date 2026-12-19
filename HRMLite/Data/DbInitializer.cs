using HRMLite.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace HRMLite.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope(); var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>(); await db.Database.MigrateAsync();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<VaiTro>>(); foreach (var role in new[] { "Employee", "Manager", "HR", "HRManager", "Admin" }) if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new VaiTro { Name = role, NormalizedName = role.ToUpper() });
        if (!await db.PhongBans.AnyAsync()) { db.PhongBans.AddRange(new PhongBan { MaPhongBan = "PB001", TenPhongBan = "Ban Giám đốc" }, new PhongBan { MaPhongBan = "PB002", TenPhongBan = "Phòng Nhân sự" }, new PhongBan { MaPhongBan = "PB003", TenPhongBan = "Phòng Công nghệ" }); await db.SaveChangesAsync(); }
        if (!await db.ChucVus.AnyAsync()) { db.ChucVus.AddRange(new ChucVu { MaChucVu = "CV001", TenChucVu = "Giám đốc", LuongCoBan = 30000000, LuongDongBaoHiem = 20000000 }, new ChucVu { MaChucVu = "CV002", TenChucVu = "Trưởng phòng", LuongCoBan = 20000000, LuongDongBaoHiem = 15000000 }, new ChucVu { MaChucVu = "CV003", TenChucVu = "Nhân viên", LuongCoBan = 12000000, LuongDongBaoHiem = 8000000 }); await db.SaveChangesAsync(); }
        if (!await db.CaLamViecs.AnyAsync()) { db.CaLamViecs.Add(new CaLamViec { TenCa = "Hành chính", GioBatDau = new TimeSpan(8, 0, 0), GioKetThuc = new TimeSpan(17, 0, 0), ThoiGianCho = 5, ThoiGianNghi = 60 }); await db.SaveChangesAsync(); }
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>(); const string email = "admin@hrmlite.local"; if (await users.FindByEmailAsync(email) == null) { var user = new AppUser { UserName = email, Email = email, EmailConfirmed = true, IsActive = true }; var result = await users.CreateAsync(user, "Admin@123"); if (result.Succeeded) await users.AddToRoleAsync(user, "Admin"); }
        await DemoDataSeeder.SeedAsync(scope.ServiceProvider);
    }
}