
using HRMLite.Data;
using HRMLite.Models;
using HRMLite.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HRMLite.Tests;

public class AttendanceServiceTests
{
    private static ApplicationDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task CheckIn_BeforeFifteenMinuteWindow_IsRejected()
    {
        await using var db = CreateDb();
        db.LichLamViecs.Add(new LichLamViec {
            NhanVienId = 1, NgayLam = new DateTime(2026, 12, 1),
            CaLamViec = new CaLamViec { TenCa = "Hành chính", GioBatDau = new TimeSpan(8,0,0), GioKetThuc = new TimeSpan(17,0,0), ThoiGianCho = 15 }
        });
        await db.SaveChangesAsync();

        var result = await new AttendanceService(db).CheckInAsync(1, new DateTime(2026, 12, 1, 7, 44, 0));

        Assert.False(result.Success);
    }

    [Fact]
    public async Task CheckIn_AfterGracePeriod_IsMarkedLate()
    {
        await using var db = CreateDb();
        db.LichLamViecs.Add(new LichLamViec {
            NhanVienId = 1, NgayLam = new DateTime(2026, 12, 1),
            CaLamViec = new CaLamViec { TenCa = "Hành chính", GioBatDau = new TimeSpan(8,0,0), GioKetThuc = new TimeSpan(17,0,0), ThoiGianCho = 15 }
        });
        await db.SaveChangesAsync();

        var result = await new AttendanceService(db).CheckInAsync(1, new DateTime(2026, 12, 1, 8, 16, 0));

        Assert.True(result.Success);
        Assert.Equal("Đi trễ", result.Status);
    }

    [Fact]
    public async Task CheckOut_WithoutCheckIn_IsRejected()
    {
        await using var db = CreateDb();
        db.LichLamViecs.Add(new LichLamViec {
            NhanVienId = 1, NgayLam = new DateTime(2026, 12, 1),
            CaLamViec = new CaLamViec { TenCa = "Hành chính", GioBatDau = new TimeSpan(8,0,0), GioKetThuc = new TimeSpan(17,0,0) }
        });
        await db.SaveChangesAsync();

        var result = await new AttendanceService(db).CheckOutAsync(1, new DateTime(2026, 12, 1, 17, 0, 0));

        Assert.False(result.Success);
    }
}
