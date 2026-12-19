using HRMLite.Models;
using HRMLite.Services;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Data;

/// <summary>
/// Dữ liệu mẫu nhỏ để test Dashboard và Bảng công tháng.
/// - Chỉ chạy ở môi trường Development.
/// - Chỉ thêm dữ liệu còn thiếu (không ghi đè / xóa dữ liệu thật), chạy nhiều lần vẫn an toàn.
/// - Dùng nhân viên đang có sẵn trong DB, không tạo nhân viên mới.
/// </summary>
public static class DemoDataSeeder
{
    private const string DemoTag = "[Demo]";

    public static async Task SeedAsync(IServiceProvider sp)
    {
        if (!sp.GetRequiredService<IHostEnvironment>().IsDevelopment()) return;

        var db = sp.GetRequiredService<ApplicationDbContext>();
        var shift = await db.CaLamViecs.Where(x => x.IsActive).OrderBy(x => x.Id).FirstOrDefaultAsync();
        var employees = await db.NhanViens.Include(x => x.ChucVu)
            .Where(x => !x.IsDeleted && (x.TrangThai == "Đang làm" || x.TrangThai == "Thử việc"))
            .OrderBy(x => x.Id).ToListAsync();
        if (shift == null || employees.Count == 0) return;

        var today = DateTime.Today;
        var firstMonth = new DateTime(today.Year, today.Month, 1).AddMonths(-2);

        await SeedContractsAsync(db, employees, today);
        await SeedAttendanceAsync(db, employees, shift, firstMonth, today);
        await SeedLeavesAsync(db, employees, today);
        await SeedPayrollsAsync(sp, db, today);
    }

    private static async Task SeedContractsAsync(ApplicationDbContext db, List<NhanVien> employees, DateTime today)
    {
        var hasContract = (await db.HopDongs.Select(x => x.NhanVienId).Distinct().ToListAsync()).ToHashSet();
        for (var i = 0; i < employees.Count; i++)
        {
            var e = employees[i];
            if (hasContract.Contains(e.Id)) continue;
            db.HopDongs.Add(new HopDong
            {
                NhanVienId = e.Id,
                SoHopDong = $"HD-DEMO-{e.Id:000}",
                LoaiHopDong = "Xác định thời hạn",
                NgayBatDau = today.AddYears(-1),
                // Nhân viên đầu tiên có hợp đồng sắp hết hạn để test cảnh báo trên Dashboard
                NgayKetThuc = i == 0 ? today.AddDays(20) : today.AddYears(1),
                MucLuong = e.ChucVu?.LuongCoBan ?? 0m,
                MucLuongDongBaoHiem = e.ChucVu?.LuongDongBaoHiem ?? 0m,
                PhuCapAnTrua = 730000m,
                IsActive = true
            });
        }
        await db.SaveChangesAsync();
    }

    private static async Task SeedAttendanceAsync(ApplicationDbContext db, List<NhanVien> employees, CaLamViec shift, DateTime firstMonth, DateTime today)
    {
        var ids = employees.Select(x => x.Id).ToArray();
        var existingAttendance = (await db.BangCongs
            .Where(x => ids.Contains(x.NhanVienId) && x.Ngay >= firstMonth && x.Ngay <= today)
            .Select(x => new { x.NhanVienId, x.Ngay }).ToListAsync())
            .Select(x => (x.NhanVienId, x.Ngay.Date)).ToHashSet();
        var existingSchedules = (await db.LichLamViecs
            .Where(x => ids.Contains(x.NhanVienId) && x.NgayLam >= firstMonth && x.NgayLam <= today)
            .Select(x => new { x.NhanVienId, x.NgayLam }).ToListAsync())
            .Select(x => (x.NhanVienId, x.NgayLam.Date)).ToHashSet();

        var breakHours = shift.ThoiGianNghi / 60m;
        var expectedHours = (decimal)(shift.GioKetThuc - shift.GioBatDau).TotalHours - breakHours;

        for (var day = firstMonth; day <= today; day = day.AddDays(1))
        {
            // Ngày làm việc: T2-T6, và luôn có "hôm nay" để Dashboard có số liệu
            var isWorkDay = day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) || day == today;
            if (!isWorkDay) continue;

            for (var i = 0; i < employees.Count; i++)
            {
                var emp = employees[i];
                if (!existingSchedules.Contains((emp.Id, day)))
                    db.LichLamViecs.Add(new LichLamViec { NhanVienId = emp.Id, CaLamViecId = shift.Id, NgayLam = day });

                if (existingAttendance.Contains((emp.Id, day))) continue;

                // Kịch bản chấm công: [phút vào so với giờ bắt đầu ca, phút ra so với giờ kết thúc, giờ OT]
                int inOffset, outOffset; decimal ot = 0m;
                if (day == today)
                {
                    // Hôm nay: NV #0, #2 đúng giờ; NV #1 đi trễ; NV #3 chưa chấm công (để test check-in)
                    switch (i % 4)
                    {
                        case 0: case 2: inOffset = -5; outOffset = 10; break;
                        case 1: inOffset = 25; outOffset = 5; break;
                        default: continue;
                    }
                }
                else
                {
                    switch ((emp.Id * 7 + day.Day * 3) % 20)
                    {
                        case 0: continue;                                   // vắng, không có bản ghi
                        case 1: case 2: inOffset = 20; outOffset = 5; break; // đi trễ
                        case 3: inOffset = -3; outOffset = -45; break;       // về sớm
                        case 4: inOffset = 15; outOffset = -30; break;       // đi trễ + về sớm
                        case 5: inOffset = -5; outOffset = 120; ot = 2m; break; // có OT
                        default: inOffset = -10 + (day.Day % 12) / 3; outOffset = 5 + (day.Day % 4) * 5; break; // đúng giờ
                    }
                }

                var checkIn = day + shift.GioBatDau + TimeSpan.FromMinutes(inOffset);
                var checkOut = day + shift.GioKetThuc + TimeSpan.FromMinutes(outOffset);
                var late = Math.Max(0, (int)(checkIn - (day + shift.GioBatDau)).TotalMinutes);
                var early = Math.Max(0, (int)((day + shift.GioKetThuc) - checkOut).TotalMinutes);
                var hours = Math.Max(0m, (decimal)(checkOut - checkIn).TotalHours - breakHours);
                var isLate = late > shift.ThoiGianCho;
                var status = isLate && early > 0 ? "Đi trễ/Về sớm" : isLate ? "Đi trễ" : early > 0 ? "Về sớm" : "Đúng giờ";

                db.BangCongs.Add(new BangCong
                {
                    NhanVienId = emp.Id,
                    Ngay = day,
                    TrangThai = status,
                    ChiTiet = new ChiTietChamCong
                    {
                        CheckIn = checkIn,
                        CheckOut = checkOut,
                        PhutDiTre = late,
                        PhutVeSom = early,
                        SoGio = Math.Round(hours, 2),
                        SoGioOT = ot,
                        CongThucTe = hours >= expectedHours * 0.75m ? 1m : hours >= expectedHours * 0.35m ? 0.5m : 0m
                    }
                });
            }
        }
        await db.SaveChangesAsync();
    }

    private static async Task SeedLeavesAsync(ApplicationDbContext db, List<NhanVien> employees, DateTime today)
    {
        if (await db.NghiPheps.AnyAsync(x => x.LyDo.StartsWith(DemoTag))) return;

        // 1 đơn đã duyệt bao gồm hôm nay (NV chưa chấm công hôm nay) -> "Nghỉ phép hôm nay"
        db.NghiPheps.Add(new NghiPhep
        {
            NhanVienId = employees[Math.Min(3, employees.Count - 1)].Id,
            LoaiNghi = "Phép năm",
            TuNgay = today,
            DenNgay = today.AddDays(1),
            LyDo = $"{DemoTag} Nghỉ phép năm",
            TrangThai = "Approved",
            SoNgayNghi = 2
        });
        // 1 đơn đang chờ duyệt -> "Đơn nghỉ chờ duyệt"
        db.NghiPheps.Add(new NghiPhep
        {
            NhanVienId = employees[Math.Min(2, employees.Count - 1)].Id,
            LoaiNghi = "Phép năm",
            TuNgay = today.AddDays(7),
            DenNgay = today.AddDays(8),
            LyDo = $"{DemoTag} Việc gia đình",
            TrangThai = "Pending",
            SoNgayNghi = 2
        });
        await db.SaveChangesAsync();
    }

    private static async Task SeedPayrollsAsync(IServiceProvider sp, ApplicationDbContext db, DateTime today)
    {
        var payroll = sp.GetRequiredService<PayrollService>();

        // 2 tháng trước: tính và chốt để có dữ liệu xu hướng lương trên Dashboard
        for (var back = 2; back >= 1; back--)
        {
            var m = new DateTime(today.Year, today.Month, 1).AddMonths(-back);
            if (await db.BangLuongs.AnyAsync(x => x.Thang == m.Month && x.Nam == m.Year)) continue;
            var result = await payroll.CalculateAsync(m.Month, m.Year);
            if (result.PayrollId.HasValue) await payroll.ApproveAsync(result.PayrollId.Value);
        }

        // Tháng hiện tại: nếu bảng lương cũ đang bằng 0 (do chưa có dữ liệu công) thì tính lại ở trạng thái Draft
        var current = await db.BangLuongs.FirstOrDefaultAsync(x => x.Thang == today.Month && x.Nam == today.Year);
        if (current != null && current.TongTien == 0m)
        {
            current.TrangThai = "Draft";
            current.NgayChot = null;
            await db.SaveChangesAsync();
            await payroll.CalculateAsync(today.Month, today.Year);
        }
    }
}
