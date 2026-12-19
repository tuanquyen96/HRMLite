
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

<<<<<<< HEAD
=======
    private static async Task AddEmployeeAsync(ApplicationDbContext db)
    {
        if (!await db.NhanViens.AnyAsync())
        {
            db.NhanViens.Add(new NhanVien
            {
                MaNhanVien = "NV01",
                HoTen = "Nhân viên kiểm thử",
                Email = "attendance@example.local",
                TrangThai = "Đang làm"
            });
            await db.SaveChangesAsync();
        }
    }

    private static async Task AddScheduleAsync(
        ApplicationDbContext db,
        int employeeId = 1,
        TimeSpan? start = null,
        TimeSpan? end = null,
        int graceMinutes = 15)
    {
        await AddEmployeeAsync(db);
        db.LichLamViecs.Add(new LichLamViec
        {
            NhanVienId = employeeId,
            NgayLam = WorkDate,
            CaLamViec = new CaLamViec
            {
                TenCa = "Hành chính",
                GioBatDau = start ?? new TimeSpan(8, 0, 0),
                GioKetThuc = end ?? new TimeSpan(17, 0, 0),
                ThoiGianCho = graceMinutes
            }
        });
        await db.SaveChangesAsync();
    }

    private static async Task AddAttendanceAsync(
        ApplicationDbContext db,
        DateTime checkIn,
        DateTime? checkOut = null,
        string status = "Đúng giờ")
    {
        db.BangCongs.Add(new BangCong
        {
            NhanVienId = 1,
            Ngay = WorkDate,
            TrangThai = status,
            ChiTiet = new ChiTietChamCong
            {
                CheckIn = checkIn,
                CheckOut = checkOut
            }
        });
        await db.SaveChangesAsync();
    }

>>>>>>> 1521a69 (Fix)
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
        var detail = await db.ChiTietChamCongs.SingleAsync();
        Assert.Equal(16, detail.PhutDiTre);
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

<<<<<<< HEAD
        var result = await new AttendanceService(db).CheckOutAsync(1, new DateTime(2026, 12, 1, 17, 0, 0));
=======
        var result = await new AttendanceService(db).CheckOutAsync(1, WorkDate.AddHours(17));

        Assert.False(result.Success);
    }

    [Fact]
    public async Task CheckIn_WithoutSchedule_IsRejected()
    {
        await using var db = CreateDb();
        await AddEmployeeAsync(db);

        var result = await new AttendanceService(db).CheckInAsync(1, WorkDate.AddHours(8));

        Assert.False(result.Success);
        Assert.Empty(await db.BangCongs.ToListAsync());
    }

    [Fact]
    public async Task CheckIn_AtEarliestAllowedTime_IsAccepted()
    {
        await using var db = CreateDb();
        await AddScheduleAsync(db);

        var result = await new AttendanceService(db).CheckInAsync(1, WorkDate.AddHours(7).AddMinutes(45));

        Assert.True(result.Success);
        Assert.Equal("Đúng giờ", result.Status);
        Assert.Single(await db.BangCongs.ToListAsync());
    }

    [Fact]
    public async Task CheckIn_Duplicate_IsRejected()
    {
        await using var db = CreateDb();
        await AddScheduleAsync(db);
        await AddAttendanceAsync(db, WorkDate.AddHours(8));

        var result = await new AttendanceService(db).CheckInAsync(1, WorkDate.AddHours(8).AddMinutes(5));

        Assert.False(result.Success);
        Assert.Single(await db.BangCongs.ToListAsync());
    }

    [Fact]
    public async Task CheckIn_ExactlyAtGraceLimit_IsOnTime()
    {
        await using var db = CreateDb();
        await AddScheduleAsync(db);

        var result = await new AttendanceService(db).CheckInAsync(1, WorkDate.AddHours(8).AddMinutes(15));

        Assert.True(result.Success);
        Assert.Equal("Đúng giờ", result.Status);
        Assert.Equal(15, (await db.ChiTietChamCongs.SingleAsync()).PhutDiTre);
    }

    [Fact]
    public async Task CheckOut_WithoutSchedule_IsRejected()
    {
        await using var db = CreateDb();
        await AddEmployeeAsync(db);

        var result = await new AttendanceService(db).CheckOutAsync(1, WorkDate.AddHours(17));

        Assert.False(result.Success);
    }

    [Fact]
    public async Task CheckOut_AfterCheckIn_RecordsWorkedHours()
    {
        await using var db = CreateDb();
        await AddScheduleAsync(db);
        await AddAttendanceAsync(db, WorkDate.AddHours(8));

        var result = await new AttendanceService(db).CheckOutAsync(1, WorkDate.AddHours(17).AddMinutes(30));
        var detail = await db.ChiTietChamCongs.SingleAsync();

        Assert.True(result.Success);
        Assert.Equal(8.5m, detail.SoGio);
        Assert.Equal(WorkDate.AddHours(17).AddMinutes(30), detail.CheckOut);
    }

    [Fact]
    public async Task CheckOut_BeforeShiftEnd_IsMarkedEarly()
    {
        await using var db = CreateDb();
        await AddScheduleAsync(db);
        await AddAttendanceAsync(db, WorkDate.AddHours(8));

        var result = await new AttendanceService(db).CheckOutAsync(1, WorkDate.AddHours(16).AddMinutes(30));

        Assert.True(result.Success);
        Assert.Equal("Về sớm", result.Status);
    }

    [Fact]
    public async Task CheckOut_Duplicate_IsRejected()
    {
        await using var db = CreateDb();
        await AddScheduleAsync(db);
        await AddAttendanceAsync(db, WorkDate.AddHours(8), WorkDate.AddHours(17));

        var result = await new AttendanceService(db).CheckOutAsync(1, WorkDate.AddHours(17).AddMinutes(5));
>>>>>>> 1521a69 (Fix)

        Assert.False(result.Success);
    }
}
