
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

<<<<<<< HEAD
=======
    private static PayrollService CreateService(ApplicationDbContext db, PayrollOptions? options = null)
    {
        return new PayrollService(db, Options.Create(options ?? new PayrollOptions { StandardWorkDays = 1 }));
    }

    private static async Task<NhanVien> AddEmployeeAsync(
        ApplicationDbContext db,
        decimal baseSalary = 22000000m,
        decimal insuranceSalary = 0m,
        string status = "Đang làm")
    {
        var position = new ChucVu
        {
            MaChucVu = "CV" + Guid.NewGuid().ToString("N")[..6],
            TenChucVu = "Nhân viên",
            LuongCoBan = baseSalary,
            LuongDongBaoHiem = insuranceSalary,
            PhuCapChucVu = 1000000m
        };
        var employee = new NhanVien
        {
            MaNhanVien = "NV" + Guid.NewGuid().ToString("N")[..6],
            HoTen = "Nhân viên thử nghiệm",
            Email = Guid.NewGuid().ToString("N") + "@example.local",
            TrangThai = status,
            ChucVu = position
        };
        db.NhanViens.Add(employee);
        await db.SaveChangesAsync();
        return employee;
    }

>>>>>>> 1521a69 (Fix)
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
        Assert.Equal(22780000m, detail.ThucLinh);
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
<<<<<<< HEAD
=======

    [Fact]
    public async Task Calculate_InvalidMonth_IsRejected()
    {
        await using var db = CreateDb();

        var result = await CreateService(db).CalculateAsync(13, 2026);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Calculate_InvalidYear_IsRejected()
    {
        await using var db = CreateDb();

        var result = await CreateService(db).CalculateAsync(12, 1999);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Calculate_NoActiveEmployees_CreatesEmptyDraft()
    {
        await using var db = CreateDb();
        await AddEmployeeAsync(db, status: "Thôi việc");

        var result = await CreateService(db).CalculateAsync(12, 2026);
        var payroll = await db.BangLuongs.SingleAsync();

        Assert.True(result.Success);
        Assert.Equal(0, payroll.TongNhanVien);
        Assert.Equal(0m, payroll.TongTien);
        Assert.Equal("Draft", payroll.TrangThai);
    }

    [Fact]
    public async Task Approve_MissingPayroll_IsRejected()
    {
        await using var db = CreateDb();

        var result = await CreateService(db).ApproveAsync(999);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Approve_DraftPayroll_ChangesStatusToApproved()
    {
        await using var db = CreateDb();
        db.BangLuongs.Add(new BangLuong { Thang = 12, Nam = 2026, TrangThai = "Draft", TongTien = 5000000m });
        await db.SaveChangesAsync();
        var payrollId = await db.BangLuongs.Select(x => x.Id).SingleAsync();

        var result = await CreateService(db).ApproveAsync(payrollId);

        Assert.True(result.Success);
        Assert.Equal("Locked", (await db.BangLuongs.FindAsync(payrollId))!.TrangThai);
    }

    [Fact]
    public async Task Calculate_RecalculatingDraft_ReplacesExistingDetails()
    {
        await using var db = CreateDb();
        var employee = await AddEmployeeAsync(db);
        var payroll = new BangLuong { Thang = 12, Nam = 2026, TrangThai = "Draft" };
        payroll.ChiTiets.Add(new ChiTietBangLuong
        {
            NhanVienId = employee.Id,
            NgayCongChuan = 1,
            NgayCongThucTe = 0,
            ThucLinh = 999m
        });
        db.BangLuongs.Add(payroll);
        db.BangCongs.Add(new BangCong
        {
            NhanVienId = employee.Id,
            Ngay = new DateTime(2026, 12, 1),
            TrangThai = "Đúng giờ",
            ChiTiet = new ChiTietChamCong
            {
                CheckIn = new DateTime(2026, 12, 1, 8, 0, 0),
                CheckOut = new DateTime(2026, 12, 1, 17, 0, 0)
            }
        });
        await db.SaveChangesAsync();

        var result = await CreateService(db).CalculateAsync(12, 2026);
        var details = await db.ChiTietBangLuongs.ToListAsync();

        Assert.True(result.Success);
        Assert.Single(details);
        Assert.Equal(22780000m, details[0].ThucLinh);
    }

    [Fact]
    public async Task Calculate_AppliesConfiguredInsuranceAndTaxRates()
    {
        await using var db = CreateDb();
        var employee = await AddEmployeeAsync(db, baseSalary: 22000000m, insuranceSalary: 8000000m);
        db.BangCongs.Add(new BangCong
        {
            NhanVienId = employee.Id,
            Ngay = new DateTime(2026, 12, 1),
            TrangThai = "Đúng giờ",
            ChiTiet = new ChiTietChamCong
            {
                CheckIn = new DateTime(2026, 12, 1, 8, 0, 0),
                CheckOut = new DateTime(2026, 12, 1, 17, 0, 0)
            }
        });
        await db.SaveChangesAsync();
        var options = new PayrollOptions
        {
            StandardWorkDays = 1,
            BhxhRate = 0.10m,
            BhytRate = 0.05m,
            PersonalIncomeTaxRate = 0.10m
        };

        var result = await CreateService(db, options).CalculateAsync(12, 2026);
        var detail = await db.ChiTietBangLuongs.SingleAsync();

        Assert.True(result.Success);
        Assert.Equal(800000m, detail.BHXH);
        Assert.Equal(400000m, detail.BHYT);
        Assert.Equal(80000m, detail.BHTN);
        Assert.Equal(2172000m, detail.ThueTNCN);
        Assert.Equal(19548000m, detail.ThucLinh);
    }
>>>>>>> 1521a69 (Fix)
}
