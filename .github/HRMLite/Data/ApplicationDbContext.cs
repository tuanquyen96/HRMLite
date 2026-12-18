using HRMLite.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace HRMLite.Data;
public class ApplicationDbContext : IdentityDbContext<AppUser, VaiTro, int>
{
 public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options):base(options){}
 public DbSet<NhanVien> NhanViens=>Set<NhanVien>(); public DbSet<PhongBan> PhongBans=>Set<PhongBan>(); public DbSet<ChucVu> ChucVus=>Set<ChucVu>();
 public DbSet<HopDong> HopDongs=>Set<HopDong>(); public DbSet<ThongTinLienHe> ThongTinLienHes=>Set<ThongTinLienHe>(); public DbSet<BangCap> BangCaps=>Set<BangCap>(); public DbSet<BaoHiem> BaoHiems=>Set<BaoHiem>();
 public DbSet<CaLamViec> CaLamViecs=>Set<CaLamViec>(); public DbSet<LichLamViec> LichLamViecs=>Set<LichLamViec>(); public DbSet<BangCong> BangCongs=>Set<BangCong>(); public DbSet<ChiTietChamCong> ChiTietChamCongs=>Set<ChiTietChamCong>();
 public DbSet<NghiPhep> NghiPheps=>Set<NghiPhep>(); public DbSet<BangLuong> BangLuongs=>Set<BangLuong>(); public DbSet<ChiTietBangLuong> ChiTietBangLuongs=>Set<ChiTietBangLuong>(); public DbSet<PhucLoi> PhucLois=>Set<PhucLoi>(); public DbSet<LuongCoBan> LuongCoBans=>Set<LuongCoBan>();
 protected override void OnModelCreating(ModelBuilder b){base.OnModelCreating(b);
  b.Entity<NhanVien>().HasIndex(x=>x.MaNhanVien).IsUnique(); b.Entity<NhanVien>().HasIndex(x=>x.Email).IsUnique();
  b.Entity<PhongBan>().HasIndex(x=>x.MaPhongBan).IsUnique(); b.Entity<ChucVu>().HasIndex(x=>x.MaChucVu).IsUnique();
  b.Entity<AppUser>().HasOne(x=>x.NhanVien).WithOne().HasForeignKey<AppUser>(x=>x.NhanVienId).OnDelete(DeleteBehavior.SetNull);
  b.Entity<NhanVien>().HasOne(x=>x.PhongBan).WithMany(x=>x.NhanViens).HasForeignKey(x=>x.PhongBanId).OnDelete(DeleteBehavior.SetNull);
  b.Entity<NhanVien>().HasOne(x=>x.ChucVu).WithMany(x=>x.NhanViens).HasForeignKey(x=>x.ChucVuId).OnDelete(DeleteBehavior.SetNull);
  b.Entity<HopDong>().HasIndex(x=>x.SoHopDong).IsUnique(); b.Entity<BangCong>().HasIndex(x=>new{x.NhanVienId,x.Ngay}).IsUnique();
  b.Entity<BangCong>().HasOne(x=>x.ChiTiet).WithOne(x=>x.BangCong).HasForeignKey<ChiTietChamCong>(x=>x.BangCongId);
  b.Entity<LichLamViec>().HasIndex(x=>new{x.NhanVienId,x.NgayLam}).IsUnique();
  b.Entity<BangLuong>().HasIndex(x=>new{x.Thang,x.Nam}).IsUnique(); b.Entity<ChiTietBangLuong>().HasIndex(x=>new{x.BangLuongId,x.NhanVienId}).IsUnique();
 }
}
