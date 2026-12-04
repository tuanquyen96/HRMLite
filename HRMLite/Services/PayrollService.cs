using System.Data;
using HRMLite.Data;
using HRMLite.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace HRMLite.Services;

public record PayrollResult(bool Success, string Message, int? PayrollId = null, decimal Total = 0);

public class PayrollService(ApplicationDbContext db, IOptions<PayrollOptions> options)
{
    private readonly PayrollOptions _options = options.Value;

    public async Task<PayrollResult> CalculateAsync(int month, int year, CancellationToken ct = default)
    {
        if (month is < 1 or > 12 || year < 2000 || year > 2100)
            return new(false, "Tháng hoặc năm không hợp lệ.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var payroll = await db.BangLuongs.Include(x => x.ChiTiets)
            .FirstOrDefaultAsync(x => x.Thang == month && x.Nam == year, ct);
        if (payroll?.TrangThai == "Approved")
            return new(false, "Bảng lương đã chốt, không thể tính lại.", payroll.Id, payroll.TongTien);

        if (payroll == null)
        {
            payroll = new BangLuong { Thang = month, Nam = year, TrangThai = "Draft" };
            db.BangLuongs.Add(payroll);
            await db.SaveChangesAsync(ct);
        }
        else
        {
            db.ChiTietBangLuongs.RemoveRange(payroll.ChiTiets);
            payroll.ChiTiets.Clear();
        }

        var from = new DateTime(year, month, 1);
        var to = from.AddMonths(1);
        var employees = await db.NhanViens.Include(x => x.ChucVu)
            .Where(x => !x.IsDeleted && x.TrangThai == "Đang làm").ToListAsync(ct);
        var employeeIds = employees.Select(x => x.Id).ToArray();

        var attendanceRows = await db.BangCongs.Include(x => x.ChiTiet)
            .Where(x => employeeIds.Contains(x.NhanVienId) && x.Ngay >= from && x.Ngay < to)
            .ToListAsync(ct);
        var schedules = await db.LichLamViecs.Include(x => x.CaLamViec)
            .Where(x => employeeIds.Contains(x.NhanVienId) && x.NgayLam >= from && x.NgayLam < to)
            .ToListAsync(ct);
        var approvedLeaves = await db.NghiPheps
            .Where(x => employeeIds.Contains(x.NhanVienId) && x.TrangThai == "Approved"
                && x.TuNgay < to && x.DenNgay >= from)
            .ToListAsync(ct);
        var allowance = await db.PhucLois.Where(x => x.IsActive)
            .SumAsync(x => (decimal?)x.SoTien, ct) ?? 0m;

        var attendanceByEmployee = attendanceRows.GroupBy(x => x.NhanVienId)
            .ToDictionary(x => x.Key, x => x.ToList());
        var schedulesByEmployee = schedules.GroupBy(x => x.NhanVienId)
            .ToDictionary(x => x.Key, x => x.ToList());
        var leavesByEmployee = approvedLeaves.GroupBy(x => x.NhanVienId)
            .ToDictionary(x => x.Key, x => x.ToList());
        var scheduleByEmployeeAndDate = schedules
            .GroupBy(x => (x.NhanVienId, x.NgayLam.Date))
            .ToDictionary(x => x.Key, x => x.First().CaLamViec);

        var total = 0m;
        foreach (var employee in employees)
        {
            var attendance = attendanceByEmployee.GetValueOrDefault(employee.Id) ?? new List<BangCong>();
            var employeeSchedules = schedulesByEmployee.GetValueOrDefault(employee.Id) ?? new List<LichLamViec>();
            var approvedLeave = leavesByEmployee.GetValueOrDefault(employee.Id) ?? new List<NghiPhep>();
            var standardDays = employeeSchedules.Count > 0 ? employeeSchedules.Count : _options.StandardWorkDays;
            var attendedDays = attendance.Count(x => x.ChiTiet?.CheckIn != null);

            int DaysInPeriod(NghiPhep leave)
            {
                var overlapStart = leave.TuNgay.Date < from ? from : leave.TuNgay.Date;
                var overlapEnd = leave.DenNgay.Date >= to ? to.AddDays(-1) : leave.DenNgay.Date;
                return overlapEnd < overlapStart ? 0 : (overlapEnd - overlapStart).Days + 1;
            }

            var paidLeave = approvedLeave.Where(x => x.LoaiNghi.Contains("phép", StringComparison.OrdinalIgnoreCase)
                && !x.LoaiNghi.Contains("không lương", StringComparison.OrdinalIgnoreCase)).Sum(DaysInPeriod);
            var unpaidLeave = approvedLeave.Where(x => x.LoaiNghi.Contains("không lương", StringComparison.OrdinalIgnoreCase))
                .Sum(DaysInPeriod);
            var actualDays = Math.Min(standardDays, attendedDays + paidLeave);
            var baseSalary = employee.ChucVu?.LuongCoBan ?? 0m;
            var dailyRate = standardDays == 0 ? 0 : baseSalary / standardDays;
            var otHours = attendance.Sum(x => x.ChiTiet?.SoGioOT ?? 0m)
                + approvedLeave.Where(x => x.LoaiNghi.Contains("OT", StringComparison.OrdinalIgnoreCase)).Sum(x => x.SoGioOT);
            const decimal shiftHours = 8m;
            var otAmount = otHours * (baseSalary / Math.Max(1, standardDays) / shiftHours) * _options.OvertimeMultiplier;
            var insuranceSalary = employee.ChucVu?.LuongDongBaoHiem ?? 0m;
            var bhxh = insuranceSalary * _options.BhxhRate;
            var bhyt = insuranceSalary * _options.BhytRate;
            var gross = dailyRate * actualDays + allowance + otAmount;
            var taxable = Math.Max(0, gross - bhxh - bhyt);
            var tax = taxable * _options.PersonalIncomeTaxRate;

            var lateEarlyMinutes = 0;
            foreach (var item in attendance)
            {
                if (item.ChiTiet?.CheckIn is not DateTime checkIn) continue;
                if (!scheduleByEmployeeAndDate.TryGetValue((employee.Id, item.Ngay.Date), out var shift) || shift == null) continue;
                var late = Math.Max(0, (int)(checkIn - (item.Ngay.Date + shift.GioBatDau
                    + TimeSpan.FromMinutes(shift.ThoiGianCho))).TotalMinutes);
                var early = item.ChiTiet.CheckOut is DateTime checkOut
                    ? Math.Max(0, (int)((item.Ngay.Date + shift.GioKetThuc) - checkOut).TotalMinutes) : 0;
                lateEarlyMinutes += late + early;
            }

            var penalty = lateEarlyMinutes * _options.LateEarlyDeductionPerMinute;
            var unpaidDeduction = dailyRate * unpaidLeave;
            var deduction = bhxh + bhyt + tax + penalty + unpaidDeduction;
            var net = Math.Max(0, gross - deduction);

            payroll.ChiTiets.Add(new ChiTietBangLuong {
                NhanVienId = employee.Id, NgayCongChuan = standardDays, NgayCongThucTe = actualDays,
                LuongCoBan = dailyRate * actualDays, PhuCap = allowance, OTAmount = otAmount,
                BHXH = bhxh, BHYT = bhyt, ThueTNCN = tax, KhauTru = penalty + unpaidDeduction,
                ThucLinh = net
            });
            total += net;
        }

        payroll.TongNhanVien = employees.Count;
        payroll.TongTien = total;
        payroll.TrangThai = "Draft";
        payroll.NgayTao = DateTime.Now;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new(true, "Đã tính bảng lương dự thảo.", payroll.Id, total);
    }

    public async Task<PayrollResult> ApproveAsync(int payrollId, CancellationToken ct = default)
    {
        var payroll = await db.BangLuongs.FirstOrDefaultAsync(x => x.Id == payrollId, ct);
        if (payroll == null) return new(false, "Không tìm thấy bảng lương.");
        if (payroll.TrangThai == "Approved") return new(false, "Bảng lương đã được chốt.", payroll.Id, payroll.TongTien);
        payroll.TrangThai = "Approved";
        await db.SaveChangesAsync(ct);
        return new(true, "Đã chốt bảng lương.", payroll.Id, payroll.TongTien);
    }
}
