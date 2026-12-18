using HRMLite.Data;
using HRMLite.Models;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Services;

public record AttendanceResult(bool Success, string Message, string? Status = null, DateTime? Time = null);

public class AttendanceService(ApplicationDbContext db)
{
    public async Task<AttendanceResult> CheckInAsync(int employeeId, DateTime now, CancellationToken ct = default)
    {
        var schedule = await db.LichLamViecs.Include(x => x.CaLamViec)
            .FirstOrDefaultAsync(x => x.NhanVienId == employeeId && x.NgayLam.Date == now.Date, ct);
        if (schedule?.CaLamViec == null) return new(false, "Bạn chưa được phân ca làm việc hôm nay.");

        var earliest = now.Date + schedule.CaLamViec.GioBatDau - TimeSpan.FromMinutes(15);
        if (now < earliest) return new(false, "Chưa đến khung giờ được phép Check-in.");

        var attendance = await db.BangCongs.Include(x => x.ChiTiet)
            .FirstOrDefaultAsync(x => x.NhanVienId == employeeId && x.Ngay.Date == now.Date, ct);
        if (attendance?.ChiTiet?.CheckIn != null) return new(false, "Bạn đã Check-in hôm nay.");

        if (attendance == null)
        {
            attendance = new BangCong { NhanVienId = employeeId, Ngay = now.Date, TrangThai = "Đúng giờ", ChiTiet = new ChiTietChamCong() };
            db.BangCongs.Add(attendance);
        }
        else if (attendance.ChiTiet == null)
        {
            attendance.ChiTiet = new ChiTietChamCong();
            db.ChiTietChamCongs.Add(attendance.ChiTiet);
        }
        attendance.ChiTiet.CheckIn = now;
        var lateLimit = now.Date + schedule.CaLamViec.GioBatDau + TimeSpan.FromMinutes(schedule.CaLamViec.ThoiGianCho);
        attendance.TrangThai = now > lateLimit ? "Đi trễ" : "Đúng giờ";
        await db.SaveChangesAsync(ct);
        return new(true, "Check-in thành công.", attendance.TrangThai, now);
    }

    public async Task<AttendanceResult> CheckOutAsync(int employeeId, DateTime now, CancellationToken ct = default)
    {
        var schedule = await db.LichLamViecs.Include(x => x.CaLamViec)
            .FirstOrDefaultAsync(x => x.NhanVienId == employeeId && x.NgayLam.Date == now.Date, ct);
        if (schedule?.CaLamViec == null) return new(false, "Không tìm thấy lịch làm việc hôm nay.");

        var attendance = await db.BangCongs.Include(x => x.ChiTiet)
            .FirstOrDefaultAsync(x => x.NhanVienId == employeeId && x.Ngay.Date == now.Date, ct);
        if (attendance?.ChiTiet?.CheckIn == null) return new(false, "Bạn cần Check-in trước khi Check-out.");
        if (attendance.ChiTiet.CheckOut != null) return new(false, "Bạn đã Check-out hôm nay.");

        attendance.ChiTiet.CheckOut = now;
        attendance.ChiTiet.SoGio = Math.Max(0, (decimal)(now - attendance.ChiTiet.CheckIn.Value).TotalHours);
        var scheduledEnd = now.Date + schedule.CaLamViec.GioKetThuc;
        if (now < scheduledEnd)
            attendance.TrangThai = attendance.TrangThai == "Đi trễ" ? "Đi trễ/Về sớm" : "Về sớm";
        await db.SaveChangesAsync(ct);
        return new(true, "Check-out thành công.", attendance.TrangThai, now);
    }
}
