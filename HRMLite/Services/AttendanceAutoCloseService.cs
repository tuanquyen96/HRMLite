using HRMLite.Data;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Services;

public class AttendanceAutoCloseService(IServiceScopeFactory scopeFactory, ILogger<AttendanceAutoCloseService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await MarkMissingCheckouts(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Không thể tự động rà soát phiên chấm công thiếu giờ ra.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task MarkMissingCheckouts(CancellationToken ct)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var now = DateTime.Now;
        var today = now.Date;
        var rows = await db.BangCongs.Include(x => x.ChiTiet)
            .Where(x => x.Ngay < today && x.ChiTiet != null && x.ChiTiet.CheckIn != null && x.ChiTiet.CheckOut == null)
            .ToListAsync(ct);

        var todayRows = await db.BangCongs.Include(x => x.ChiTiet)
            .Where(x => x.Ngay >= today && x.Ngay < today.AddDays(1) && x.ChiTiet != null
                && x.ChiTiet.CheckIn != null && x.ChiTiet.CheckOut == null)
            .ToListAsync(ct);

        var candidates = rows.Concat(todayRows).ToList();
        foreach (var row in candidates)
        {
            if (await db.BangLuongs.AnyAsync(x => x.Thang == row.Ngay.Month && x.Nam == row.Ngay.Year
                && (x.TrangThai == "Locked" || x.TrangThai == "Approved"), ct))
                continue;

            var schedule = await db.LichLamViecs.Include(x => x.CaLamViec)
                .FirstOrDefaultAsync(x => x.NhanVienId == row.NhanVienId && x.NgayLam >= row.Ngay.Date
                    && x.NgayLam < row.Ngay.Date.AddDays(1), ct);
            if (schedule?.CaLamViec == null) continue;

            var closeAt = row.Ngay.Date + schedule.CaLamViec.GioKetThuc + TimeSpan.FromMinutes(30);
            if (now < closeAt) continue;
            row.TrangThai = "Thiếu giờ ra";
        }

        if (candidates.Count > 0)
            await db.SaveChangesAsync(ct);
    }
}
