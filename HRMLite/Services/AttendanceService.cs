using HRMLite.Data;
using HRMLite.Models;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Services;

public record AttendanceResult(bool Success, string Message, string? Status = null, DateTime? Time = null);

public class AttendanceService(ApplicationDbContext db)
{
    public async Task<AttendanceResult> CheckInAsync(int employeeId, DateTime now, CancellationToken ct = default)
    {
        if (await IsPayrollLocked(now, ct))
            return new(false, "Kỳ lương tháng này đã chốt. Không thể thay đổi dữ liệu chấm công.");

        var employee = await db.NhanViens.FirstOrDefaultAsync(x => x.Id == employeeId && !x.IsDeleted && (x.TrangThai == "Đang làm" || x.TrangThai == "Thử việc"), ct);
        if (employee == null) return new(false, "Hồ sơ nhân viên không hoạt động.");

        var schedule = await db.LichLamViecs.Include(x => x.CaLamViec)
            .FirstOrDefaultAsync(x => x.NhanVienId == employeeId && x.NgayLam >= now.Date && x.NgayLam < now.Date.AddDays(1), ct);
        if (schedule?.CaLamViec == null) return new(false, "Bạn chưa được phân ca làm việc hôm nay.");

        var earliest = now.Date + schedule.CaLamViec.GioBatDau - TimeSpan.FromMinutes(15);
        if (now < earliest) return new(false, "Chưa đến khung giờ được phép Check-in.");

        var attendance = await db.BangCongs.Include(x => x.ChiTiet)
            .FirstOrDefaultAsync(x => x.NhanVienId == employeeId && x.Ngay >= now.Date && x.Ngay < now.Date.AddDays(1), ct);
        if (attendance?.ChiTiet?.CheckIn != null) return new(false, "Bạn đã Check-in hôm nay.");

        if (attendance == null)
        {
            attendance = new BangCong { NhanVienId = employeeId, Ngay = now.Date, TrangThai = "Đúng giờ", ChiTiet = new ChiTietChamCong() };
            db.BangCongs.Add(attendance);
        }
        else if (attendance.ChiTiet == null)
        {
            attendance.ChiTiet = new ChiTietChamCong();
        }

        attendance.ChiTiet.CheckIn = now;
        var scheduledStart = now.Date + schedule.CaLamViec.GioBatDau;
        attendance.ChiTiet.PhutDiTre = Math.Max(0, (int)(now - scheduledStart).TotalMinutes);
        attendance.ChiTiet.PhutVeSom = 0;
        attendance.ChiTiet.CongThucTe = 0m;
        attendance.TrangThai = attendance.ChiTiet.PhutDiTre > schedule.CaLamViec.ThoiGianCho ? "Đi trễ" : "Đúng giờ";

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            return new(false, "Dữ liệu chấm công hôm nay đã được ghi nhận. Vui lòng tải lại trang.");
        }

        return new(true, "Check-in thành công.", attendance.TrangThai, now);
    }

    public async Task<AttendanceResult> CheckOutAsync(int employeeId, DateTime now, CancellationToken ct = default)
    {
        if (await IsPayrollLocked(now, ct))
            return new(false, "Kỳ lương tháng này đã chốt. Không thể thay đổi dữ liệu chấm công.");

        var schedule = await db.LichLamViecs.Include(x => x.CaLamViec)
            .FirstOrDefaultAsync(x => x.NhanVienId == employeeId && x.NgayLam >= now.Date && x.NgayLam < now.Date.AddDays(1), ct);
        if (schedule?.CaLamViec == null) return new(false, "Không tìm thấy lịch làm việc hôm nay.");

        var attendance = await db.BangCongs.Include(x => x.ChiTiet)
            .FirstOrDefaultAsync(x => x.NhanVienId == employeeId && x.Ngay >= now.Date && x.Ngay < now.Date.AddDays(1), ct);
        if (attendance?.ChiTiet?.CheckIn == null) return new(false, "Bạn cần Check-in trước khi Check-out.");
        if (attendance.ChiTiet.CheckOut != null) return new(false, "Bạn đã Check-out hôm nay.");
        if (now < attendance.ChiTiet.CheckIn.Value) return new(false, "Thời điểm Check-out không hợp lệ.");

        attendance.ChiTiet.CheckOut = now;
        var elapsedHours = (decimal)(now - attendance.ChiTiet.CheckIn.Value).TotalHours;
        var breakHours = schedule.CaLamViec.ThoiGianNghi / 60m;
        attendance.ChiTiet.SoGio = Math.Max(0, elapsedHours - breakHours);

        var scheduledStart = now.Date + schedule.CaLamViec.GioBatDau;
        var scheduledEnd = now.Date + schedule.CaLamViec.GioKetThuc;
        attendance.ChiTiet.PhutDiTre = Math.Max(0, (int)(attendance.ChiTiet.CheckIn.Value - scheduledStart).TotalMinutes);
        attendance.ChiTiet.PhutVeSom = Math.Max(0, (int)(scheduledEnd - now).TotalMinutes);
        var expectedHours = Math.Max(1m, (decimal)(schedule.CaLamViec.GioKetThuc - schedule.CaLamViec.GioBatDau).TotalHours - breakHours);
        attendance.ChiTiet.CongThucTe = attendance.ChiTiet.SoGio >= expectedHours * 0.75m ? 1m
            : attendance.ChiTiet.SoGio >= expectedHours * 0.35m ? 0.5m : 0m;
        if (attendance.ChiTiet.PhutDiTre > schedule.CaLamViec.ThoiGianCho && attendance.ChiTiet.PhutVeSom > 0)
            attendance.TrangThai = "Đi trễ/Về sớm";
        else if (attendance.ChiTiet.PhutDiTre > schedule.CaLamViec.ThoiGianCho)
            attendance.TrangThai = "Đi trễ";
        else if (attendance.ChiTiet.PhutVeSom > 0)
            attendance.TrangThai = "Về sớm";
        else if (attendance.TrangThai != "Thiếu giờ ra")
            attendance.TrangThai = "Đúng giờ";

        await db.SaveChangesAsync(ct);
        return new(true, "Check-out thành công.", attendance.TrangThai, now);
    }

    private async Task<bool> IsPayrollLocked(DateTime date, CancellationToken ct)
    {
        return await db.BangLuongs.AnyAsync(x => x.Thang == date.Month && x.Nam == date.Year
            && (x.TrangThai == "Locked" || x.TrangThai == "Approved"), ct);
    }
}
