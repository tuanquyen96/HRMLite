/* CHI DUNG TREN DATABASE TEST HRMLiteDb, KHONG CHAY TREN DATABASE THAT. */
SET NOCOUNT ON;

DECLARE @Prefix NVARCHAR(20) = N'PERF7-';
DECLARE @PhongBanId INT = (SELECT TOP (1) Id FROM dbo.PhongBans WHERE IsDeleted = 0 ORDER BY Id);
DECLARE @ChucVuId INT = (SELECT TOP (1) Id FROM dbo.ChucVus WHERE IsDeleted = 0 ORDER BY Id);

IF @PhongBanId IS NULL OR @ChucVuId IS NULL
BEGIN
    THROW 50001, N'Can co it nhat mot phong ban va mot chuc vu truoc khi tao du lieu performance.', 1;
END;

;WITH Numbers AS
(
    SELECT TOP (1000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS RowNo
    FROM sys.all_objects AS a
    CROSS JOIN sys.all_objects AS b
)
INSERT INTO dbo.NhanViens
(
    MaNhanVien, HoTen, Email, SoDienThoai, NgaySinh, GioiTinh, DiaChi,
    NgayVaoLam, TrangThai, PhongBanId, ChucVuId, AnhDaiDien, IsDeleted,
    SoNgayPhepNam, SoNgayPhepDaDung
)
SELECT
    CONCAT(@Prefix, RIGHT(CONCAT('0000', n.RowNo), 4)),
    CONCAT(N'Nhân viên hiệu năng ', n.RowNo),
    CONCAT('perf7-', n.RowNo, '@hrmlite.local'),
    NULL,
    NULL,
    NULL,
    NULL,
    CONVERT(date, '20260101'),
    N'Đang làm',
    @PhongBanId,
    @ChucVuId,
    NULL,
    0,
    12,
    0
FROM Numbers AS n
WHERE NOT EXISTS
(
    SELECT 1 FROM dbo.NhanViens AS e
    WHERE e.MaNhanVien = CONCAT(@Prefix, RIGHT(CONCAT('0000', n.RowNo), 4))
);

SELECT COUNT(*) AS PerformanceEmployeeCount
FROM dbo.NhanViens
WHERE MaNhanVien LIKE N'PERF7-%';
