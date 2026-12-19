using HRMLite.Data;
using HRMLite.Models;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Services;

public record LeaveResult(bool Success, string Message, int? RequestId = null);

public class LeaveService(ApplicationDbContext db)
{
    public async Task<LeaveResult> CreateAsync(int employeeId, string leaveType, DateTime start, DateTime end,
        string reason, bool emergency, DateTime now, decimal overtimeHours = 0,
        DateTime? proposedCheckIn = null, DateTime? proposedCheckOut = null, CancellationToken ct = default)
    {
        if (start.Date > end.Date || string.IsNullOrWhiteSpace(reason) || string.IsNullOrWhiteSpace(leaveType))
            return new(false, "Khoảng thời gian, loại đơn hoặc lý do nghỉ không hợp lệ.");

        var isOvertime = leaveType.Contains("OT", StringComparison.OrdinalIgnoreCase);
        var isExplanation = leaveType.Contains("Giải trình", StringComparison.OrdinalIgnoreCase);
        if (isOvertime && overtimeHours <= 0)
            return new(false, "Đơn làm thêm giờ phải có số giờ OT lớn hơn 0.");
        if (isExplanation && (start.Date != end.Date || (proposedCheckIn == null && proposedCheckOut == null)))
            return new(false, "Đơn giải trình phải thuộc một ngày và có ít nhất một thời điểm chấm công đề xuất.");
        if (!emergency && !isOvertime && !isExplanation && start < now.AddHours(24))
            return new(false, "Đơn nghỉ phải được gửi trước ít nhất 24 giờ. Nếu đột xuất, hãy đánh dấu đơn đột xuất.");
        if (!await db.NhanViens.AnyAsync(x => x.Id == employeeId && !x.IsDeleted && (x.TrangThai == "Đang làm" || x.TrangThai == "Thử việc"), ct))
            return new(false, "Không tìm thấy nhân viên đang hoạt động.");
        if (await IsPeriodLocked(start.Date, end.Date, ct))
            return new(false, "Kỳ lương của khoảng thời gian này đã chốt. Không thể tạo đơn bổ sung.");

        if (proposedCheckIn.HasValue && proposedCheckOut.HasValue && proposedCheckOut <= proposedCheckIn)
            return new(false, "Giờ ra đề xuất phải sau giờ vào đề xuất.");

        var days = (end.Date - start.Date).Days + 1;
        var request = new NghiPhep {
            NhanVienId = employeeId,
            LoaiNghi = leaveType.Trim(),
            TuNgay = start.Date,
            DenNgay = end.Date,
            LyDo = reason.Trim(),
            LaDotXuat = emergency,
            SoNgayNghi = days,
            SoGioOT = isOvertime ? overtimeHours : 0,
            GioVaoDeXuat = proposedCheckIn,
            GioRaDeXuat = proposedCheckOut,
            TrangThai = "Pending",
            NgayTao = now
        };
        db.NghiPheps.Add(request);
        await db.SaveChangesAsync(ct);
        return new(true, "Đã gửi đơn thành công.", request.Id);
    }

    public async Task<LeaveResult> ReviewAsync(int requestId, int reviewerId, bool approve, string? reason, CancellationToken ct = default)
    {
        var request = await db.NghiPheps.Include(x => x.NhanVien)
            .FirstOrDefaultAsync(x => x.Id == requestId, ct);
        if (request == null) return new(false, "Không tìm thấy đơn.");
        if (request.TrangThai != "Pending") return new(false, "Đơn này đã được xử lý.");
        if (!approve && string.IsNullOrWhiteSpace(reason)) return new(false, "Cần nhập lý do từ chối.");
        if (await IsPeriodLocked(request.TuNgay.Date, request.DenNgay.Date, ct))
            return new(false, "Kỳ lương của đơn này đã chốt. Không thể thay đổi đơn từ.");

        if (approve && request.LoaiNghi.Contains("phép", StringComparison.OrdinalIgnoreCase))
        {
            var employee = request.NhanVien!;
            var start = request.TuNgay.Date;
            var end = request.DenNgay.Date.AddDays(1);
            var scheduledLeaveDays = await db.LichLamViecs.CountAsync(x => x.NhanVienId == employee.Id
                && x.NgayLam >= start && x.NgayLam < end, ct);
            if (scheduledLeaveDays == 0)
            {
                for (var date = start; date < end; date = date.AddDays(1))
                    if (date.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday) scheduledLeaveDays++;
            }
            if (employee.SoNgayPhepDaDung + scheduledLeaveDays > employee.SoNgayPhepNam)
                return new(false, "Nhân viên không còn đủ quỹ phép năm.");
            employee.SoNgayPhepDaDung += scheduledLeaveDays;
            request.SoNgayNghi = scheduledLeaveDays;
        }

        if (approve && request.LoaiNghi.Contains("Giải trình", StringComparison.OrdinalIgnoreCase))
        {
            var day = request.TuNgay.Date;
            var attendance = await db.BangCongs.Include(x => x.ChiTiet)
                .FirstOrDefaultAsync(x => x.NhanVienId == request.NhanVienId && x.Ngay >= day && x.Ngay < day.AddDays(1), ct);
            if (attendance == null)
            {
                attendance = new BangCong { NhanVienId = request.NhanVienId, Ngay = day, TrangThai = "Đã giải trình", ChiTiet = new ChiTietChamCong() };
                db.BangCongs.Add(attendance);
            }
            else if (attendance.ChiTiet == null)
            {
                attendance.ChiTiet = new ChiTietChamCong();
            }

            if (request.GioVaoDeXuat.HasValue) attendance.ChiTiet.CheckIn = day + request.GioVaoDeXuat.Value.TimeOfDay;
            if (request.GioRaDeXuat.HasValue) attendance.ChiTiet.CheckOut = day + request.GioRaDeXuat.Value.TimeOfDay;
            var shift = await db.LichLamViecs.Include(x => x.CaLamViec)
                .Where(x => x.NhanVienId == request.NhanVienId && x.NgayLam >= day && x.NgayLam < day.AddDays(1))
                .Select(x => x.CaLamViec)
                .FirstOrDefaultAsync(ct);
            if (shift != null)
            {
                var scheduledStart = day + shift.GioBatDau;
                attendance.ChiTiet.PhutDiTre = attendance.ChiTiet.CheckIn.HasValue
                    ? Math.Max(0, (int)(attendance.ChiTiet.CheckIn.Value - scheduledStart).TotalMinutes) : 0;
                var scheduledEnd = day + shift.GioKetThuc;
                attendance.ChiTiet.PhutVeSom = attendance.ChiTiet.CheckOut.HasValue
                    ? Math.Max(0, (int)(scheduledEnd - attendance.ChiTiet.CheckOut.Value).TotalMinutes) : 0;
                if (attendance.ChiTiet.CheckIn.HasValue && attendance.ChiTiet.CheckOut.HasValue)
                {
                    var breakHours = shift.ThoiGianNghi / 60m;
                    attendance.ChiTiet.SoGio = Math.Max(0, (decimal)(attendance.ChiTiet.CheckOut.Value - attendance.ChiTiet.CheckIn.Value).TotalHours - breakHours);
                    var expectedHours = Math.Max(1m, (decimal)(shift.GioKetThuc - shift.GioBatDau).TotalHours - breakHours);
                    attendance.ChiTiet.CongThucTe = attendance.ChiTiet.SoGio >= expectedHours * 0.75m ? 1m
                        : attendance.ChiTiet.SoGio >= expectedHours * 0.35m ? 0.5m : 0m;
                }
            }
            attendance.TrangThai = "Đã giải trình";
        }

        request.TrangThai = approve ? "Approved" : "Rejected";
        request.NguoiDuyetId = reviewerId;
        request.LyDoTuChoi = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        await db.SaveChangesAsync(ct);
        return new(true, approve ? "Đã duyệt đơn." : "Đã từ chối đơn.");
    }

    private async Task<bool> IsPeriodLocked(DateTime start, DateTime end, CancellationToken ct)
    {
        var month = new DateTime(start.Year, start.Month, 1);
        var lastMonth = new DateTime(end.Year, end.Month, 1);
        while (month <= lastMonth)
        {
            if (await db.BangLuongs.AnyAsync(x => x.Thang == month.Month && x.Nam == month.Year
                && (x.TrangThai == "Locked" || x.TrangThai == "Approved"), ct)) return true;
            month = month.AddMonths(1);
        }
        return false;
    }
}
