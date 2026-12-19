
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
<<<<<<< HEAD
=======

    [Fact]
    public async Task Create_InvalidDateRange_IsRejected()
    {
        await using var db = await CreateDbAsync();
        var employeeId = await db.NhanViens.Select(x => x.Id).SingleAsync();

        var result = await new LeaveService(db).CreateAsync(employeeId, "Phép năm",
            TestNow.AddDays(5), TestNow.AddDays(4), "Lý do", false, TestNow);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Create_EmptyReason_IsRejected()
    {
        await using var db = await CreateDbAsync();
        var employeeId = await db.NhanViens.Select(x => x.Id).SingleAsync();

        var result = await new LeaveService(db).CreateAsync(employeeId, "Phép năm",
            TestNow.AddDays(3), TestNow.AddDays(3), "   ", false, TestNow);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Create_EmptyLeaveType_IsRejected()
    {
        await using var db = await CreateDbAsync();
        var employeeId = await db.NhanViens.Select(x => x.Id).SingleAsync();

        var result = await new LeaveService(db).CreateAsync(employeeId, " ",
            TestNow.AddDays(3), TestNow.AddDays(3), "Lý do", false, TestNow);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Create_OvertimeWithoutHours_IsRejected()
    {
        await using var db = await CreateDbAsync();
        var employeeId = await db.NhanViens.Select(x => x.Id).SingleAsync();

        var result = await new LeaveService(db).CreateAsync(employeeId, "Làm thêm giờ (OT)",
            TestNow.AddDays(3), TestNow.AddDays(3), "Làm thêm", false, TestNow, 0);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Create_UnknownEmployee_IsRejected()
    {
        await using var db = await CreateDbAsync();

        var result = await new LeaveService(db).CreateAsync(999, "Phép năm",
            TestNow.AddDays(3), TestNow.AddDays(3), "Lý do", false, TestNow);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Create_ValidFutureRequest_IsSavedAsPending()
    {
        await using var db = await CreateDbAsync();
        var employeeId = await db.NhanViens.Select(x => x.Id).SingleAsync();

        var result = await new LeaveService(db).CreateAsync(employeeId, "Phép năm",
            TestNow.AddDays(3), TestNow.AddDays(4), "Việc gia đình", false, TestNow);
        var request = await db.NghiPheps.SingleAsync();

        Assert.True(result.Success);
        Assert.Equal("Pending", request.TrangThai);
        Assert.Equal(2, request.SoNgayNghi);
    }

    [Fact]
    public async Task Review_UnknownRequest_IsRejected()
    {
        await using var db = await CreateDbAsync();

        var result = await new LeaveService(db).ReviewAsync(999, 5, true, null);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Review_RejectionWithoutReason_IsRejected()
    {
        await using var db = await CreateDbAsync();
        var employeeId = await db.NhanViens.Select(x => x.Id).SingleAsync();
        db.NghiPheps.Add(NewRequest(employeeId));
        await db.SaveChangesAsync();
        var requestId = await db.NghiPheps.Select(x => x.Id).SingleAsync();

        var result = await new LeaveService(db).ReviewAsync(requestId, 5, false, " ");

        Assert.False(result.Success);
        Assert.Equal("Pending", (await db.NghiPheps.FindAsync(requestId))!.TrangThai);
    }

    [Fact]
    public async Task Review_Rejection_SavesStatusAndReason()
    {
        await using var db = await CreateDbAsync();
        var employeeId = await db.NhanViens.Select(x => x.Id).SingleAsync();
        db.NghiPheps.Add(NewRequest(employeeId));
        await db.SaveChangesAsync();
        var requestId = await db.NghiPheps.Select(x => x.Id).SingleAsync();

        var result = await new LeaveService(db).ReviewAsync(requestId, 5, false, "Thiếu hồ sơ");
        var request = await db.NghiPheps.FindAsync(requestId);

        Assert.True(result.Success);
        Assert.Equal("Rejected", request!.TrangThai);
        Assert.Equal("Thiếu hồ sơ", request.LyDoTuChoi);
    }

    [Fact]
    public async Task Review_Approval_IncreasesUsedAnnualLeave()
    {
        await using var db = await CreateDbAsync(annualDays: 12, usedDays: 2);
        var employee = await db.NhanViens.SingleAsync();
        db.NghiPheps.Add(NewRequest(employee.Id, days: 2));
        await db.SaveChangesAsync();
        var requestId = await db.NghiPheps.Select(x => x.Id).SingleAsync();

        var result = await new LeaveService(db).ReviewAsync(requestId, 5, true, null);

        Assert.True(result.Success);
        Assert.Equal(4, (await db.NhanViens.FindAsync(employee.Id))!.SoNgayPhepDaDung);
    }

    [Fact]
    public async Task Review_ApprovalExceedingAnnualBalance_IsRejected()
    {
        await using var db = await CreateDbAsync(annualDays: 3, usedDays: 2);
        var employee = await db.NhanViens.SingleAsync();
        db.NghiPheps.Add(NewRequest(employee.Id, days: 2));
        await db.SaveChangesAsync();
        var requestId = await db.NghiPheps.Select(x => x.Id).SingleAsync();

        var result = await new LeaveService(db).ReviewAsync(requestId, 5, true, null);

        Assert.False(result.Success);
        Assert.Equal("Pending", (await db.NghiPheps.FindAsync(requestId))!.TrangThai);
        Assert.Equal(2, (await db.NhanViens.FindAsync(employee.Id))!.SoNgayPhepDaDung);
    }

    [Fact]
    public async Task Review_Approval_SavesOptionalApproverNote()
    {
        await using var db = await CreateDbAsync();
        var employeeId = await db.NhanViens.Select(x => x.Id).SingleAsync();
        db.NghiPheps.Add(NewRequest(employeeId));
        await db.SaveChangesAsync();
        var requestId = await db.NghiPheps.Select(x => x.Id).SingleAsync();

        var result = await new LeaveService(db).ReviewAsync(requestId, 5, true, "Đã đối chiếu lịch làm việc");
        var request = await db.NghiPheps.FindAsync(requestId);

        Assert.True(result.Success);
        Assert.Equal("Approved", request!.TrangThai);
        Assert.Equal("Đã đối chiếu lịch làm việc", request.LyDoTuChoi);
    }

    [Fact]
    public async Task Create_WhenPayrollPeriodIsLocked_IsRejected()
    {
        await using var db = await CreateDbAsync();
        var employeeId = await db.NhanViens.Select(x => x.Id).SingleAsync();
        db.BangLuongs.Add(new BangLuong { Thang = 12, Nam = 2026, TrangThai = "Locked" });
        await db.SaveChangesAsync();

        var result = await new LeaveService(db).CreateAsync(employeeId, "Phép năm",
            new DateTime(2026, 12, 15), new DateTime(2026, 12, 15), "Nghỉ phép", false, TestNow);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Review_AlreadyProcessedRequest_IsRejected()
    {
        await using var db = await CreateDbAsync();
        var employeeId = await db.NhanViens.Select(x => x.Id).SingleAsync();
        db.NghiPheps.Add(NewRequest(employeeId, status: "Approved"));
        await db.SaveChangesAsync();
        var requestId = await db.NghiPheps.Select(x => x.Id).SingleAsync();

        var result = await new LeaveService(db).ReviewAsync(requestId, 5, false, "Thay đổi quyết định");

        Assert.False(result.Success);
    }
>>>>>>> 1521a69 (Fix)
}
