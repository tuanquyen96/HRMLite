using HRMLite.Data;
using HRMLite.Models;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Services;

public record LeaveResult(bool Success, string Message, int? RequestId = null);

public class LeaveService(ApplicationDbContext db)
{
    public async Task<LeaveResult> CreateAsync(int employeeId, string leaveType, DateTime start, DateTime end,
        string reason, bool emergency, DateTime now, decimal overtimeHours = 0, CancellationToken ct = default)
    {
        if (start.Date > end.Date || string.IsNullOrWhiteSpace(reason) || string.IsNullOrWhiteSpace(leaveType))
            return new(false, "Khoảng thời gian, loại đơn hoặc lý do nghỉ không hợp lệ.");
        var isOvertime = leaveType.Contains("OT", StringComparison.OrdinalIgnoreCase);
        if (isOvertime && overtimeHours <= 0)
            return new(false, "Đơn làm thêm giờ phải có số giờ OT lớn hơn 0.");
        if (!emergency && start < now.AddHours(24))
            return new(false, "Đơn nghỉ phải được gửi trước ít nhất 24 giờ. Nếu đột xuất, hãy đánh dấu đơn đột xuất.");
        if (!await db.NhanViens.AnyAsync(x => x.Id == employeeId && !x.IsDeleted, ct))
            return new(false, "Không tìm thấy nhân viên.");

        var days = (end.Date - start.Date).Days + 1;
        var request = new NghiPhep {
            NhanVienId = employeeId, LoaiNghi = leaveType.Trim(), TuNgay = start.Date, DenNgay = end.Date,
            LyDo = reason.Trim(), LaDotXuat = emergency, SoNgayNghi = days, SoGioOT = isOvertime ? overtimeHours : 0,
            TrangThai = "Pending", NgayTao = now
        };
        db.NghiPheps.Add(request);
        await db.SaveChangesAsync(ct);
        return new(true, "Đã gửi đơn nghỉ phép.", request.Id);
    }

    public async Task<LeaveResult> ReviewAsync(int requestId, int reviewerId, bool approve, string? reason, CancellationToken ct = default)
    {
        var request = await db.NghiPheps.Include(x => x.NhanVien)
            .FirstOrDefaultAsync(x => x.Id == requestId, ct);
        if (request == null) return new(false, "Không tìm thấy đơn.");
        if (request.TrangThai != "Pending") return new(false, "Đơn này đã được xử lý.");
        if (!approve && string.IsNullOrWhiteSpace(reason)) return new(false, "Cần nhập lý do từ chối.");

        if (approve && request.LoaiNghi.Contains("phép", StringComparison.OrdinalIgnoreCase))
        {
            var employee = request.NhanVien!;
            if (employee.SoNgayPhepDaDung + request.SoNgayNghi > employee.SoNgayPhepNam)
                return new(false, "Nhân viên không còn đủ quỹ phép năm.");
            employee.SoNgayPhepDaDung += request.SoNgayNghi;
        }

        request.TrangThai = approve ? "Approved" : "Rejected";
        request.NguoiDuyetId = reviewerId;
        request.LyDoTuChoi = approve ? null : reason!.Trim();
        await db.SaveChangesAsync(ct);
        return new(true, approve ? "Đã duyệt đơn." : "Đã từ chối đơn.");
    }
}
