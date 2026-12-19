using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace HRMLite.Models;
public class NhanVien
{
    public int Id { get; set; }
    [Required, StringLength(20)] public string MaNhanVien { get; set; } = "";
    [Required, StringLength(120)] public string HoTen { get; set; } = "";
    [Required, EmailAddress, StringLength(150)] public string Email { get; set; } = "";
    [StringLength(20)] public string? SoDienThoai { get; set; }
    public DateTime? NgaySinh { get; set; }
    [StringLength(20)] public string? GioiTinh { get; set; }
    [StringLength(250)] public string? DiaChi { get; set; }
    public DateTime NgayVaoLam { get; set; } = DateTime.Today;
    [StringLength(30)] public string TrangThai { get; set; } = "Đang làm";
    public int? PhongBanId { get; set; } public PhongBan? PhongBan { get; set; }
    public int? ChucVuId { get; set; } public ChucVu? ChucVu { get; set; }
    [StringLength(300)] public string? AnhDaiDien { get; set; }
    public bool IsDeleted { get; set; }
    public int SoNgayPhepNam { get; set; } = 12;
    public int SoNgayPhepDaDung { get; set; }
    public ICollection<HopDong> HopDongs { get; set; } = new List<HopDong>();
    public ICollection<ThongTinLienHe> ThongTinLienHes { get; set; } = new List<ThongTinLienHe>();
    public ICollection<BangCap> BangCaps { get; set; } = new List<BangCap>();
    public ICollection<BaoHiem> BaoHiems { get; set; } = new List<BaoHiem>();
}
public class PhongBan { public int Id { get; set; } [Required,StringLength(20)] public string MaPhongBan {get;set;}=""; [Required,StringLength(120)] public string TenPhongBan {get;set;}=""; public int? PhongBanChaId {get;set;} [StringLength(300)] public string? MoTa {get;set;} public bool IsDeleted {get;set;} public ICollection<NhanVien> NhanViens {get;set;}=new List<NhanVien>(); }
public class ChucVu { public int Id {get;set;} [Required,StringLength(20)] public string MaChucVu {get;set;}=""; [Required,StringLength(120)] public string TenChucVu {get;set;}=""; [Column(TypeName="decimal(18,2)")] public decimal LuongCoBan {get;set;} [Column(TypeName="decimal(18,2)")] public decimal LuongDongBaoHiem {get;set;} [Column(TypeName="decimal(18,2)")] public decimal PhuCapChucVu {get;set;} public bool IsDeleted {get;set;} public ICollection<NhanVien> NhanViens {get;set;}=new List<NhanVien>(); }
public class HopDong { public int Id {get;set;} public int NhanVienId {get;set;} public NhanVien? NhanVien {get;set;} [Required,StringLength(50)] public string SoHopDong {get;set;}=""; [Required,StringLength(50)] public string LoaiHopDong {get;set;}=""; public DateTime NgayBatDau {get;set;} public DateTime? NgayKetThuc {get;set;} [Column(TypeName="decimal(18,2)")] public decimal MucLuong {get;set;} [Column(TypeName="decimal(18,2)")] public decimal MucLuongDongBaoHiem {get;set;} [Column(TypeName="decimal(18,2)")] public decimal PhuCapAnTrua {get;set;} public bool IsActive {get;set;}=true; }
public class ThongTinLienHe { public int Id {get;set;} public int NhanVienId {get;set;} public NhanVien? NhanVien {get;set;} [Required,StringLength(80)] public string MoiQuanHe {get;set;}=""; [Required,StringLength(120)] public string HoTen {get;set;}=""; [Required,StringLength(20)] public string SoDienThoai {get;set;}=""; [StringLength(250)] public string? DiaChi {get;set;} }
public class BangCap { public int Id {get;set;} public int NhanVienId {get;set;} public NhanVien? NhanVien {get;set;} [Required,StringLength(150)] public string TenBangCap {get;set;}=""; [StringLength(150)] public string? DonViCap {get;set;} public int? NamTotNghiep {get;set;} }
public class BaoHiem { public int Id {get;set;} public int NhanVienId {get;set;} public NhanVien? NhanVien {get;set;} [Required,StringLength(30)] public string LoaiBaoHiem {get;set;}=""; [Required,StringLength(40)] public string SoThe {get;set;}=""; public DateTime? TuNgay {get;set;} public DateTime? DenNgay {get;set;} }
public class CaLamViec { public int Id {get;set;} [Required,StringLength(80)] public string TenCa {get;set;}=""; public TimeSpan GioBatDau {get;set;} public TimeSpan GioKetThuc {get;set;} public int ThoiGianNghi {get;set;}=60; public int ThoiGianCho {get;set;}=5; public bool IsActive {get;set;}=true; }
public class LichLamViec { public int Id {get;set;} public int NhanVienId {get;set;} public NhanVien? NhanVien {get;set;} public int CaLamViecId {get;set;} public CaLamViec? CaLamViec {get;set;} public DateTime NgayLam {get;set;} }
public class BangCong { public int Id {get;set;} public int NhanVienId {get;set;} public NhanVien? NhanVien {get;set;} public DateTime Ngay {get;set;} [StringLength(30)] public string TrangThai {get;set;}="Chưa chấm công"; public ChiTietChamCong? ChiTiet {get;set;} }
public class ChiTietChamCong { public int Id {get;set;} public int BangCongId {get;set;} public BangCong? BangCong {get;set;} public DateTime? CheckIn {get;set;} public DateTime? CheckOut {get;set;} public int PhutDiTre {get;set;} public int PhutVeSom {get;set;} [Column(TypeName="decimal(4,2)")] public decimal CongThucTe {get;set;} [Column(TypeName="decimal(6,2)")] public decimal SoGio {get;set;} [Column(TypeName="decimal(8,2)")] public decimal SoGioOT {get;set;} }
public class NghiPhep { public int Id {get;set;} public int NhanVienId {get;set;} public NhanVien? NhanVien {get;set;} [Required,StringLength(40)] public string LoaiNghi {get;set;}="Phép năm"; public DateTime TuNgay {get;set;} public DateTime DenNgay {get;set;} [Required,StringLength(500)] public string LyDo {get;set;}=""; [StringLength(30)] public string TrangThai {get;set;}="Pending"; public int? NguoiDuyetId {get;set;} public bool LaDotXuat {get;set;} public DateTime NgayTao {get;set;}=DateTime.Now; [StringLength(500)] public string? LyDoTuChoi {get;set;} public int SoNgayNghi {get;set;} [Column(TypeName="decimal(8,2)")] public decimal SoGioOT {get;set;} public DateTime? GioVaoDeXuat {get;set;} public DateTime? GioRaDeXuat {get;set;} }
public class BangLuong { public int Id {get;set;} public int Thang {get;set;} public int Nam {get;set;} public int SoNgayCongChuan {get;set;}=22; public int TongNhanVien {get;set;} [Column(TypeName="decimal(18,2)")] public decimal TongTien {get;set;} [StringLength(30)] public string TrangThai {get;set;}="Draft"; public DateTime NgayTao {get;set;}=DateTime.Now; public DateTime? NgayChot {get;set;} public ICollection<ChiTietBangLuong> ChiTiets {get;set;}=new List<ChiTietBangLuong>(); }
public class ChiTietBangLuong { public int Id {get;set;} public int BangLuongId {get;set;} public BangLuong? BangLuong {get;set;} public int NhanVienId {get;set;} public NhanVien? NhanVien {get;set;} public decimal NgayCongChuan {get;set;} public decimal NgayCongThucTe {get;set;} public decimal LuongCoBan {get;set;} public decimal PhuCap {get;set;} public decimal Thuong {get;set;} public decimal KhauTru {get;set;} public decimal KhauTruBoSung {get;set;} public decimal OTAmount {get;set;} public decimal BHXH {get;set;} public decimal BHYT {get;set;} public decimal BHTN {get;set;} public decimal ThueTNCN {get;set;} public decimal ThucLinh {get;set;} }
public class PhucLoi { public int Id {get;set;} [Required,StringLength(100)] public string TenPhucLoi {get;set;}=""; [Column(TypeName="decimal(18,2)")] public decimal SoTien {get;set;} public bool IsActive {get;set;}=true; }
public class LuongCoBan { public int Id {get;set;} public int ChucVuId {get;set;} public ChucVu? ChucVu {get;set;} [Column(TypeName="decimal(18,2)")] public decimal SoTien {get;set;} public DateTime HieuLucTu {get;set;} public DateTime? HieuLucDen {get;set;} }
