
using HRMLite.Data;
using HRMLite.Models;
using HRMLite.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HRMLite.Tests;

public class LeaveServiceTests
{
    [Fact]
    public async Task Create_WithoutTwentyFourHourNotice_IsRejected()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new ApplicationDbContext(options);
        db.NhanViens.Add(new NhanVien { MaNhanVien = "NV01", HoTen = "Test", Email = "test@local", TrangThai = "Đang làm" });
        await db.SaveChangesAsync();
        var employeeId = await db.NhanViens.Select(x => x.Id).SingleAsync();

        var result = await new LeaveService(db).CreateAsync(employeeId, "Phép năm",
            DateTime.Now.AddHours(12), DateTime.Now.AddHours(36), "Việc cá nhân", false, DateTime.Now);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Create_EmergencyRequest_IsAcceptedWithinTwentyFourHours()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new ApplicationDbContext(options);
        db.NhanViens.Add(new NhanVien { MaNhanVien = "NV01", HoTen = "Test", Email = "test@local", TrangThai = "Đang làm" });
        await db.SaveChangesAsync();
        var employeeId = await db.NhanViens.Select(x => x.Id).SingleAsync();

        var result = await new LeaveService(db).CreateAsync(employeeId, "Phép năm",
            DateTime.Now.AddHours(12), DateTime.Now.AddHours(12), "Việc đột xuất", true, DateTime.Now);

        Assert.True(result.Success);
    }
}
