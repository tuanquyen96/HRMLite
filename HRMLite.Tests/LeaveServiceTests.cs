using HRMLite.Data;
using HRMLite.Models;
using HRMLite.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HRMLite.Tests;

public class LeaveServiceTests
{
    private static readonly DateTime TestNow = new(2026, 12, 12, 8, 0, 0);

    private static async Task<ApplicationDbContext> CreateDbAsync(int annualDays = 12, int usedDays = 0)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var db = new ApplicationDbContext(options);
        db.NhanViens.Add(new NhanVien
        {
            MaNhanVien = "NV01",
            HoTen = "Nhân viên kiểm thử",
            Email = "test@example.local",
            TrangThai = "Đang làm",
            SoNgayPhepNam = annualDays,
            SoNgayPhepDaDung = usedDays
        });
        await db.SaveChangesAsync();
        return db;
    }

    private static NghiPhep NewRequest(int employeeId, string leaveType = "Phép năm", int days = 2, string status = "Pending")
    {
        return new NghiPhep
        {
            NhanVienId = employeeId,
            LoaiNghi = leaveType,
            TuNgay = TestNow.Date.AddDays(3),
            DenNgay = TestNow.Date.AddDays(3 + days - 1),
            SoNgayNghi = days,
            LyDo = "Lý do kiểm thử",
            TrangThai = status,
            NgayTao = TestNow
        };
    }

    [Fact]
    public async Task Create_WithoutTwentyFourHourNotice_IsRejected()
    {
        await using var db = await CreateDbAsync();
        var employeeId = await db.NhanViens.Select(x => x.Id).SingleAsync();

        var result = await new LeaveService(db).CreateAsync(employeeId, "Phép năm",
            TestNow.AddHours(12), TestNow.AddHours(36), "Việc cá nhân", false, TestNow);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Create_EmergencyRequest_IsAcceptedWithinTwentyFourHours()
    {
        await using var db = await CreateDbAsync();
        var employeeId = await db.NhanViens.Select(x => x.Id).SingleAsync();

        var result = await new LeaveService(db).CreateAsync(employeeId, "Phép năm",
            TestNow.AddHours(12), TestNow.AddHours(12), "Việc đột xuất", true, TestNow);

        Assert.True(result.Success);
    }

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
}
