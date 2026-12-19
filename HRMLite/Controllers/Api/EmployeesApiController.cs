using HRMLite.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRMLite.Controllers.Api;

[ApiController, Route("api/employees"), Authorize(Roles = "HR,HRManager,Admin,Manager")]
public class EmployeesApiController(ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(string? q, int page = 1, int pageSize = 20, int? departmentId = null, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.NhanViens.Include(x => x.PhongBan).Include(x => x.ChucVu)
            .Where(x => !x.IsDeleted).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(x => x.MaNhanVien.Contains(q) || x.HoTen.Contains(q) || x.Email.Contains(q));
        if (departmentId.HasValue) query = query.Where(x => x.PhongBanId == departmentId.Value);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(x => x.MaNhanVien).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new {
                x.Id, x.MaNhanVien, x.HoTen, x.Email, x.SoDienThoai, x.TrangThai,
                Department = x.PhongBan == null ? null : x.PhongBan.TenPhongBan,
                Position = x.ChucVu == null ? null : x.ChucVu.TenChucVu
            }).ToListAsync(ct);
        return Ok(new { page, pageSize, total, items });
    }
}
