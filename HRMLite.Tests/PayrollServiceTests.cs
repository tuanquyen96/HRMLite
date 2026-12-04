
using HRMLite.Data;
using HRMLite.Models;
using HRMLite.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Options;
using Xunit;

namespace HRMLite.Tests;

public class PayrollServiceTests
{
    private static ApplicationDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ApplicationDbContext(options);
    }

    [Fact]
    public async Task Calculate_UsesAttendanceAndCreatesDraftPayroll()
    {
        await using var db = CreateDb();
        var position = new ChucVu { MaChucVu = "CV01", TenChucVu = "Nhân viên", LuongCoBan = 22000000 };
        db.ChucVus.Add(position);
        db.NhanViens.Add(new NhanVien {
            MaNhanVien = "NV01", HoTen = "Nhân viên thử nghiệm", Email = "test@example.local",
            TrangThai = "Đang làm", ChucVu = position
        });
        await db.SaveChangesAsync();
        var employee = await db.NhanViens.SingleAsync();
        db.LichLamViecs.Add(new LichLamViec { NhanVienId = employee.Id, NgayLam = new DateTime(2026, 12, 1) });
        db.BangCongs.Add(new BangCong {
            NhanVienId = employee.Id, Ngay = new DateTime(2026, 12, 1), TrangThai = "Đúng giờ",
            ChiTiet = new ChiTietChamCong { CheckIn = new DateTime(2026, 12, 1, 8, 0, 0), CheckOut = new DateTime(2026, 12, 1, 17, 0, 0) }
        });
        await db.SaveChangesAsync();

        var service = new PayrollService(db, Options.Create(new PayrollOptions { StandardWorkDays = 1 }));
        var result = await service.CalculateAsync(12, 2026);

        Assert.True(result.Success);
        var detail = await db.ChiTietBangLuongs.SingleAsync();
        Assert.Equal(22000000m, detail.ThucLinh);
        Assert.Equal("Draft", (await db.BangLuongs.SingleAsync()).TrangThai);
    }

    [Fact]
    public async Task ApprovedPayroll_CannotBeRecalculated()
    {
        await using var db = CreateDb();
        db.BangLuongs.Add(new BangLuong { Thang = 12, Nam = 2026, TrangThai = "Approved", TongTien = 123m });
        await db.SaveChangesAsync();

        var service = new PayrollService(db, Options.Create(new PayrollOptions()));
        var result = await service.CalculateAsync(12, 2026);

        Assert.False(result.Success);
        Assert.Equal(123m, result.Total);
    }
}
