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

    public async Task<PayrollResult> CalculateAsync(int month, int year, int? standardWorkDays = null, CancellationToken ct = default)
    {
        if (month is < 1 or > 12 || year < 2000 || year > 2100)
            return new(false, "Tháng hoặc năm không hợp lệ.");

        var standardDays = standardWorkDays ?? _options.StandardWorkDays;
        if (standardDays is < 1 or > 31)
            return new(false, "Số ngày công chuẩn phải từ 1 đến 31.");

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var payroll = await db.BangLuongs.Include(x => x.ChiTiets)
            .FirstOrDefaultAsync(x => x.Thang == month && x.Nam == year, ct);
        if (IsLocked(payroll?.TrangThai))
            return new(false, "Bảng lương đã chốt, không thể tính lại.", payroll!.Id, payroll.TongTien);

        if (payroll == null)
        {
            payroll = new BangLuong { Thang = month, Nam = year, TrangThai = "Draft", SoNgayCongChuan = standardDays };
            db.BangLuongs.Add(payroll);
            await db.SaveChangesAsync(ct);
        }
        else
        {
            db.ChiTietBangLuongs.RemoveRange(payroll.ChiTiets);
            payroll.ChiTiets.Clear();
            payroll.SoNgayCongChuan = standardDays;
        }

        var from = new DateTime(year, month, 1);
        var to = from.AddMonths(1);
        var employees = await db.NhanViens.Include(x => x.ChucVu)
            .Where(x => !x.IsDeleted && (x.TrangThai == "Đang làm" || x.TrangThai == "Thử việc")).ToListAsync(ct);
        var employeeIds = employees.Select(x => x.Id).ToArray();

        var attendanceRows = await db.BangCongs.Include(x => x.ChiTiet)
            .Where(x => employeeIds.Contains(x.NhanVienId) && x.Ngay >= from && x.Ngay < to)
            .ToListAsync(ct);
        var schedules = await db.LichLamViecs.Include(x => x.CaLamViec)
            .Where(x => employeeIds.Contains(x.NhanVienId) && x.NgayLam >= from && x.NgayLam < to)
            .ToListAsync(ct);
        var approvedRequests = await db.NghiPheps
            .Where(x => employeeIds.Contains(x.NhanVienId) && x.TrangThai == "Approved"
                && x.TuNgay < to && x.DenNgay >= from)
            .ToListAsync(ct);
        var contracts = await db.HopDongs
            .Where(x => employeeIds.Contains(x.NhanVienId) && x.IsActive
                && x.NgayBatDau < to && (x.NgayKetThuc == null || x.NgayKetThuc >= from))
            .OrderByDescending(x => x.NgayBatDau)
            .ToListAsync(ct);
        var allowance = await db.PhucLois.Where(x => x.IsActive)
            .SumAsync(x => (decimal?)x.SoTien, ct) ?? 0m;

        var attendanceByEmployee = attendanceRows.GroupBy(x => x.NhanVienId)
            .ToDictionary(x => x.Key, x => x.ToList());
        var schedulesByEmployee = schedules.GroupBy(x => x.NhanVienId)
            .ToDictionary(x => x.Key, x => x.ToList());
        var requestsByEmployee = approvedRequests.GroupBy(x => x.NhanVienId)
            .ToDictionary(x => x.Key, x => x.ToList());
        var contractByEmployee = contracts.GroupBy(x => x.NhanVienId)
            .ToDictionary(x => x.Key, x => x.First());
        var scheduleByEmployeeAndDate = schedules
            .GroupBy(x => (x.NhanVienId, x.NgayLam.Date))
            .ToDictionary(x => x.Key, x => x.First().CaLamViec);

        var total = 0m;
        foreach (var employee in employees)
        {
            var attendance = attendanceByEmployee.GetValueOrDefault(employee.Id) ?? new List<BangCong>();
            var employeeSchedules = schedulesByEmployee.GetValueOrDefault(employee.Id) ?? new List<LichLamViec>();
            var requests = requestsByEmployee.GetValueOrDefault(employee.Id) ?? new List<NghiPhep>();
            var standard = employeeSchedules.Count > 0 ? Math.Min(standardDays, employeeSchedules.Count) : standardDays;

            var attendanceUnitsByDate = new Dictionary<DateTime, decimal>();
            foreach (var row in attendance)
            {
                if (row.ChiTiet?.CheckIn == null) continue;
                if (row.ChiTiet.CheckOut == null)
                {
                    attendanceUnitsByDate[row.Ngay.Date] = 0m;
                    continue;
                }

                var workedHours = row.ChiTiet.SoGio;
                var expectedHours = 8m;
                var breakHours = 0m;
                if (scheduleByEmployeeAndDate.TryGetValue((employee.Id, row.Ngay.Date), out var shift) && shift != null)
                {
                    breakHours = shift.ThoiGianNghi / 60m;
                    expectedHours = Math.Max(1m, (decimal)(shift.GioKetThuc - shift.GioBatDau).TotalHours - breakHours);
                }
                if (workedHours <= 0) workedHours = Math.Max(0m, (decimal)(row.ChiTiet.CheckOut.Value - row.ChiTiet.CheckIn.Value).TotalHours - breakHours);
                var computedUnits = row.ChiTiet.CongThucTe;
                attendanceUnitsByDate[row.Ngay.Date] = computedUnits > 0m ? computedUnits
                    : workedHours >= expectedHours * 0.75m ? 1m
                    : workedHours >= expectedHours * 0.35m ? 0.5m : 0m;
            }

            var paidLeaveDates = ExpandApprovedDates(requests.Where(x => x.LoaiNghi.Contains("phép", StringComparison.OrdinalIgnoreCase)
                && !x.LoaiNghi.Contains("không lương", StringComparison.OrdinalIgnoreCase)), from, to);
            var scheduledDates = employeeSchedules.Select(x => x.NgayLam.Date).ToHashSet();
            var paidLeaveUnits = paidLeaveDates.Count(date => scheduledDates.Contains(date) && !attendanceUnitsByDate.ContainsKey(date));
            var attendedUnits = attendanceUnitsByDate.Values.Sum();
            var actualDays = Math.Min(standard, attendedUnits + paidLeaveUnits);

            contractByEmployee.TryGetValue(employee.Id, out var contract);
            var baseSalary = (contract?.MucLuong ?? 0m) > 0m ? contract!.MucLuong : employee.ChucVu?.LuongCoBan ?? 0m;
            var positionInsuranceSalary = employee.ChucVu?.LuongDongBaoHiem ?? 0m;
            var insuranceSalary = (contract?.MucLuongDongBaoHiem ?? 0m) > 0m
                ? contract!.MucLuongDongBaoHiem
                : positionInsuranceSalary > 0m ? positionInsuranceSalary : baseSalary;
            var lunchAllowance = contract?.PhuCapAnTrua ?? 0m;
            var positionAllowance = employee.ChucVu?.PhuCapChucVu ?? 0m;
            var dailyRate = standard == 0 ? 0m : baseSalary / standard;
            var otHours = attendance.Sum(x => x.ChiTiet?.SoGioOT ?? 0m)
                + requests.Where(x => x.LoaiNghi.Contains("OT", StringComparison.OrdinalIgnoreCase)).Sum(x => x.SoGioOT);
            var otAmount = otHours * (baseSalary / Math.Max(1, standard) / 8m) * _options.OvertimeMultiplier;
            var bonus = 0m;
            var allowanceTotal = allowance + lunchAllowance + positionAllowance;

            var bhxh = insuranceSalary * _options.BhxhRate;
            var bhyt = insuranceSalary * _options.BhytRate;
            var bhtn = insuranceSalary * _options.BhtnRate;
            var gross = dailyRate * actualDays + allowanceTotal + otAmount + bonus;
            var taxable = Math.Max(0m, gross - bhxh - bhyt - bhtn);
            var tax = taxable * _options.PersonalIncomeTaxRate;

            var lateEarlyMinutes = 0;
            foreach (var item in attendance)
            {
                if (item.ChiTiet?.CheckIn is not DateTime checkIn) continue;
                if (!scheduleByEmployeeAndDate.TryGetValue((employee.Id, item.Ngay.Date), out var shift) || shift == null) continue;
                var late = item.ChiTiet.PhutDiTre > 0 ? item.ChiTiet.PhutDiTre
                    : Math.Max(0, (int)(checkIn - (item.Ngay.Date + shift.GioBatDau)).TotalMinutes);
                var early = item.ChiTiet.PhutVeSom > 0 ? item.ChiTiet.PhutVeSom
                    : item.ChiTiet.CheckOut is DateTime checkOut
                        ? Math.Max(0, (int)((item.Ngay.Date + shift.GioKetThuc) - checkOut).TotalMinutes) : 0;
                lateEarlyMinutes += late + early;
            }

            var penalty = lateEarlyMinutes * _options.LateEarlyDeductionPerMinute;
            var otherDeduction = penalty;
            var net = Math.Max(0m, gross - bhxh - bhyt - bhtn - tax - otherDeduction);

            payroll.ChiTiets.Add(new ChiTietBangLuong {
                NhanVienId = employee.Id,
                NgayCongChuan = standard,
                NgayCongThucTe = actualDays,
                LuongCoBan = dailyRate * actualDays,
                PhuCap = allowanceTotal,
                Thuong = bonus,
                OTAmount = otAmount,
                BHXH = bhxh,
                BHYT = bhyt,
                BHTN = bhtn,
                ThueTNCN = tax,
                KhauTru = otherDeduction,
                KhauTruBoSung = 0m,
                ThucLinh = net
            });
            total += net;
        }

        payroll.TongNhanVien = employees.Count;
        payroll.TongTien = total;
        payroll.TrangThai = "Draft";
        payroll.NgayChot = null;
        payroll.NgayTao = DateTime.Now;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return new(true, "Đã tính bảng lương dự thảo.", payroll.Id, total);
    }

    public async Task<PayrollResult> AdjustDetailAsync(int payrollId, int detailId, decimal bonus, decimal extraDeduction, CancellationToken ct = default)
    {
        if (bonus < 0 || extraDeduction < 0)
            return new(false, "Tiền thưởng và khấu trừ bổ sung không được âm.");

        var payroll = await db.BangLuongs.Include(x => x.ChiTiets)
            .FirstOrDefaultAsync(x => x.Id == payrollId, ct);
        if (payroll == null) return new(false, "Không tìm thấy kỳ lương.");
        if (IsLocked(payroll.TrangThai)) return new(false, "Kỳ lương đã chốt, không thể điều chỉnh.", payroll.Id, payroll.TongTien);

        var detail = payroll.ChiTiets.FirstOrDefault(x => x.Id == detailId);
        if (detail == null) return new(false, "Không tìm thấy phiếu lương.");

        detail.Thuong = bonus;
        detail.KhauTruBoSung = extraDeduction;
        detail.ThucLinh = Math.Max(0m, detail.LuongCoBan + detail.PhuCap + detail.Thuong + detail.OTAmount
            - detail.BHXH - detail.BHYT - detail.BHTN - detail.ThueTNCN - detail.KhauTru - detail.KhauTruBoSung);
        payroll.TongTien = payroll.ChiTiets.Sum(x => x.ThucLinh);
        await db.SaveChangesAsync(ct);
        return new(true, "Đã cập nhật thưởng và khấu trừ.", payroll.Id, payroll.TongTien);
    }

    public async Task<PayrollResult> ApproveAsync(int payrollId, CancellationToken ct = default)
    {
        var payroll = await db.BangLuongs.FirstOrDefaultAsync(x => x.Id == payrollId, ct);
        if (payroll == null) return new(false, "Không tìm thấy bảng lương.");
        if (IsLocked(payroll.TrangThai)) return new(false, "Bảng lương đã được chốt.", payroll.Id, payroll.TongTien);
        payroll.TrangThai = "Locked";
        payroll.NgayChot = DateTime.Now;
        await db.SaveChangesAsync(ct);
        return new(true, "Đã chốt khóa bảng lương.", payroll.Id, payroll.TongTien);
    }

    private static bool IsLocked(string? status) => status == "Locked" || status == "Approved";

    private static HashSet<DateTime> ExpandApprovedDates(IEnumerable<NghiPhep> requests, DateTime from, DateTime to)
    {
        var dates = new HashSet<DateTime>();
        foreach (var request in requests)
        {
            var start = request.TuNgay.Date < from ? from : request.TuNgay.Date;
            var end = request.DenNgay.Date >= to ? to.AddDays(-1) : request.DenNgay.Date;
            for (var date = start; date <= end; date = date.AddDays(1)) dates.Add(date);
        }
        return dates;
    }
}
