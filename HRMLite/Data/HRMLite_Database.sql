IF DB_ID(N'HRMLiteDb') IS NULL
    CREATE DATABASE HRMLiteDb;
GO
USE HRMLiteDb;
GO

CREATE TABLE dbo.AspNetRoles (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Name nvarchar(256) NULL,
    NormalizedName nvarchar(256) NULL,
    ConcurrencyStamp nvarchar(max) NULL
);
CREATE UNIQUE INDEX RoleNameIndex ON dbo.AspNetRoles(NormalizedName) WHERE NormalizedName IS NOT NULL;

CREATE TABLE dbo.PhongBans (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    MaPhongBan nvarchar(20) NOT NULL,
    TenPhongBan nvarchar(120) NOT NULL,
    PhongBanChaId int NULL,
    MoTa nvarchar(300) NULL,
    IsDeleted bit NOT NULL DEFAULT 0
);
CREATE UNIQUE INDEX IX_PhongBans_MaPhongBan ON dbo.PhongBans(MaPhongBan);

CREATE TABLE dbo.ChucVus (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    MaChucVu nvarchar(20) NOT NULL,
    TenChucVu nvarchar(120) NOT NULL,
    LuongCoBan decimal(18,2) NOT NULL,
    LuongDongBaoHiem decimal(18,2) NOT NULL,
    IsDeleted bit NOT NULL DEFAULT 0
);
CREATE UNIQUE INDEX IX_ChucVus_MaChucVu ON dbo.ChucVus(MaChucVu);

CREATE TABLE dbo.NhanViens (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    MaNhanVien nvarchar(20) NOT NULL,
    HoTen nvarchar(120) NOT NULL,
    Email nvarchar(150) NOT NULL,
    SoDienThoai nvarchar(20) NULL,
    NgaySinh datetime2 NULL,
    GioiTinh nvarchar(20) NULL,
    DiaChi nvarchar(250) NULL,
    NgayVaoLam datetime2 NOT NULL,
    TrangThai nvarchar(30) NOT NULL,
    PhongBanId int NULL,
    ChucVuId int NULL,
    AnhDaiDien nvarchar(300) NULL,
    IsDeleted bit NOT NULL DEFAULT 0,
    CONSTRAINT FK_NhanViens_PhongBans FOREIGN KEY(PhongBanId) REFERENCES dbo.PhongBans(Id) ON DELETE SET NULL,
    CONSTRAINT FK_NhanViens_ChucVus FOREIGN KEY(ChucVuId) REFERENCES dbo.ChucVus(Id) ON DELETE SET NULL
);
CREATE UNIQUE INDEX IX_NhanViens_MaNhanVien ON dbo.NhanViens(MaNhanVien);
CREATE UNIQUE INDEX IX_NhanViens_Email ON dbo.NhanViens(Email);

CREATE TABLE dbo.AspNetUsers (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    UserName nvarchar(256) NULL,
    NormalizedUserName nvarchar(256) NULL,
    Email nvarchar(256) NULL,
    NormalizedEmail nvarchar(256) NULL,
    EmailConfirmed bit NOT NULL,
    PasswordHash nvarchar(max) NULL,
    SecurityStamp nvarchar(max) NULL,
    ConcurrencyStamp nvarchar(max) NULL,
    PhoneNumber nvarchar(max) NULL,
    PhoneNumberConfirmed bit NOT NULL,
    TwoFactorEnabled bit NOT NULL,
    LockoutEnd datetimeoffset NULL,
    LockoutEnabled bit NOT NULL,
    AccessFailedCount int NOT NULL,
    NhanVienId int NULL,
    IsActive bit NOT NULL DEFAULT 1,
    CONSTRAINT FK_AspNetUsers_NhanViens FOREIGN KEY(NhanVienId) REFERENCES dbo.NhanViens(Id) ON DELETE SET NULL
);
CREATE INDEX EmailIndex ON dbo.AspNetUsers(NormalizedEmail);
CREATE UNIQUE INDEX UserNameIndex ON dbo.AspNetUsers(NormalizedUserName) WHERE NormalizedUserName IS NOT NULL;

CREATE TABLE dbo.AspNetRoleClaims (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    RoleId int NOT NULL,
    ClaimType nvarchar(max) NULL,
    ClaimValue nvarchar(max) NULL,
    CONSTRAINT FK_AspNetRoleClaims_AspNetRoles FOREIGN KEY(RoleId) REFERENCES dbo.AspNetRoles(Id) ON DELETE CASCADE
);
CREATE INDEX IX_AspNetRoleClaims_RoleId ON dbo.AspNetRoleClaims(RoleId);

CREATE TABLE dbo.AspNetUserClaims (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    UserId int NOT NULL,
    ClaimType nvarchar(max) NULL,
    ClaimValue nvarchar(max) NULL,
    CONSTRAINT FK_AspNetUserClaims_AspNetUsers FOREIGN KEY(UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE
);
CREATE INDEX IX_AspNetUserClaims_UserId ON dbo.AspNetUserClaims(UserId);

CREATE TABLE dbo.AspNetUserLogins (
    LoginProvider nvarchar(128) NOT NULL,
    ProviderKey nvarchar(128) NOT NULL,
    ProviderDisplayName nvarchar(max) NULL,
    UserId int NOT NULL,
    CONSTRAINT PK_AspNetUserLogins PRIMARY KEY(LoginProvider, ProviderKey),
    CONSTRAINT FK_AspNetUserLogins_AspNetUsers FOREIGN KEY(UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE
);
CREATE INDEX IX_AspNetUserLogins_UserId ON dbo.AspNetUserLogins(UserId);

CREATE TABLE dbo.AspNetUserRoles (
    UserId int NOT NULL,
    RoleId int NOT NULL,
    CONSTRAINT PK_AspNetUserRoles PRIMARY KEY(UserId, RoleId),
    CONSTRAINT FK_AspNetUserRoles_AspNetUsers FOREIGN KEY(UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE,
    CONSTRAINT FK_AspNetUserRoles_AspNetRoles FOREIGN KEY(RoleId) REFERENCES dbo.AspNetRoles(Id) ON DELETE CASCADE
);
CREATE INDEX IX_AspNetUserRoles_RoleId ON dbo.AspNetUserRoles(RoleId);

CREATE TABLE dbo.AspNetUserTokens (
    UserId int NOT NULL,
    LoginProvider nvarchar(128) NOT NULL,
    Name nvarchar(128) NOT NULL,
    Value nvarchar(max) NULL,
    CONSTRAINT PK_AspNetUserTokens PRIMARY KEY(UserId, LoginProvider, Name),
    CONSTRAINT FK_AspNetUserTokens_AspNetUsers FOREIGN KEY(UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE
);

CREATE TABLE dbo.HopDongs (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    NhanVienId int NOT NULL,
    SoHopDong nvarchar(50) NOT NULL,
    LoaiHopDong nvarchar(50) NOT NULL,
    NgayBatDau datetime2 NOT NULL,
    NgayKetThuc datetime2 NULL,
    MucLuong decimal(18,2) NOT NULL,
    CONSTRAINT FK_HopDongs_NhanViens FOREIGN KEY(NhanVienId) REFERENCES dbo.NhanViens(Id) ON DELETE CASCADE
);
CREATE UNIQUE INDEX IX_HopDongs_SoHopDong ON dbo.HopDongs(SoHopDong);

CREATE TABLE dbo.ThongTinLienHes (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    NhanVienId int NOT NULL,
    MoiQuanHe nvarchar(80) NOT NULL,
    HoTen nvarchar(120) NOT NULL,
    SoDienThoai nvarchar(20) NOT NULL,
    DiaChi nvarchar(250) NULL,
    CONSTRAINT FK_ThongTinLienHes_NhanViens FOREIGN KEY(NhanVienId) REFERENCES dbo.NhanViens(Id) ON DELETE CASCADE
);
CREATE TABLE dbo.BangCaps (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    NhanVienId int NOT NULL,
    TenBangCap nvarchar(150) NOT NULL,
    DonViCap nvarchar(150) NULL,
    NamTotNghiep int NULL,
    CONSTRAINT FK_BangCaps_NhanViens FOREIGN KEY(NhanVienId) REFERENCES dbo.NhanViens(Id) ON DELETE CASCADE
);
CREATE TABLE dbo.BaoHiems (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    NhanVienId int NOT NULL,
    LoaiBaoHiem nvarchar(30) NOT NULL,
    SoThe nvarchar(40) NOT NULL,
    TuNgay datetime2 NULL,
    DenNgay datetime2 NULL,
    CONSTRAINT FK_BaoHiems_NhanViens FOREIGN KEY(NhanVienId) REFERENCES dbo.NhanViens(Id) ON DELETE CASCADE
);
CREATE TABLE dbo.CaLamViecs (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    TenCa nvarchar(80) NOT NULL,
    GioBatDau time NOT NULL,
    GioKetThuc time NOT NULL,
    ThoiGianCho int NOT NULL DEFAULT 15,
    IsActive bit NOT NULL DEFAULT 1
);
CREATE TABLE dbo.LichLamViecs (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    NhanVienId int NOT NULL,
    CaLamViecId int NOT NULL,
    NgayLam datetime2 NOT NULL,
    CONSTRAINT FK_LichLamViecs_NhanViens FOREIGN KEY(NhanVienId) REFERENCES dbo.NhanViens(Id) ON DELETE CASCADE,
    CONSTRAINT FK_LichLamViecs_CaLamViecs FOREIGN KEY(CaLamViecId) REFERENCES dbo.CaLamViecs(Id) ON DELETE CASCADE
);
CREATE TABLE dbo.BangCongs (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    NhanVienId int NOT NULL,
    Ngay datetime2 NOT NULL,
    TrangThai nvarchar(30) NOT NULL,
    CONSTRAINT FK_BangCongs_NhanViens FOREIGN KEY(NhanVienId) REFERENCES dbo.NhanViens(Id) ON DELETE CASCADE
);
CREATE UNIQUE INDEX IX_BangCongs_NhanVienId_Ngay ON dbo.BangCongs(NhanVienId, Ngay);
CREATE TABLE dbo.ChiTietChamCongs (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    BangCongId int NOT NULL,
    CheckIn datetime2 NULL,
    CheckOut datetime2 NULL,
    SoGio decimal(6,2) NOT NULL,
    CONSTRAINT FK_ChiTietChamCongs_BangCongs FOREIGN KEY(BangCongId) REFERENCES dbo.BangCongs(Id) ON DELETE CASCADE
);
CREATE UNIQUE INDEX IX_ChiTietChamCongs_BangCongId ON dbo.ChiTietChamCongs(BangCongId);
CREATE TABLE dbo.NghiPheps (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    NhanVienId int NOT NULL,
    LoaiNghi nvarchar(40) NOT NULL,
    TuNgay datetime2 NOT NULL,
    DenNgay datetime2 NOT NULL,
    LyDo nvarchar(500) NOT NULL,
    TrangThai nvarchar(30) NOT NULL,
    NguoiDuyetId int NULL,
    CONSTRAINT FK_NghiPheps_NhanViens FOREIGN KEY(NhanVienId) REFERENCES dbo.NhanViens(Id) ON DELETE CASCADE
);
CREATE TABLE dbo.BangLuongs (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    Thang int NOT NULL,
    Nam int NOT NULL,
    TongNhanVien int NOT NULL,
    TongTien decimal(18,2) NOT NULL,
    TrangThai nvarchar(30) NOT NULL,
    NgayTao datetime2 NOT NULL
);
CREATE UNIQUE INDEX IX_BangLuongs_Thang_Nam ON dbo.BangLuongs(Thang, Nam);
CREATE TABLE dbo.ChiTietBangLuongs (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    BangLuongId int NOT NULL,
    NhanVienId int NOT NULL,
    NgayCongChuan decimal(18,2) NOT NULL,
    NgayCongThucTe decimal(18,2) NOT NULL,
    LuongCoBan decimal(18,2) NOT NULL,
    PhuCap decimal(18,2) NOT NULL,
    KhauTru decimal(18,2) NOT NULL,
    ThucLinh decimal(18,2) NOT NULL,
    CONSTRAINT FK_ChiTietBangLuongs_BangLuongs FOREIGN KEY(BangLuongId) REFERENCES dbo.BangLuongs(Id) ON DELETE CASCADE,
    CONSTRAINT FK_ChiTietBangLuongs_NhanViens FOREIGN KEY(NhanVienId) REFERENCES dbo.NhanViens(Id) ON DELETE CASCADE
);
CREATE UNIQUE INDEX IX_ChiTietBangLuongs_BangLuongId_NhanVienId ON dbo.ChiTietBangLuongs(BangLuongId, NhanVienId);
CREATE TABLE dbo.PhucLois (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    TenPhucLoi nvarchar(100) NOT NULL,
    SoTien decimal(18,2) NOT NULL,
    IsActive bit NOT NULL DEFAULT 1
);
CREATE TABLE dbo.LuongCoBans (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    ChucVuId int NOT NULL,
    SoTien decimal(18,2) NOT NULL,
    HieuLucTu datetime2 NOT NULL,
    HieuLucDen datetime2 NULL,
    CONSTRAINT FK_LuongCoBans_ChucVus FOREIGN KEY(ChucVuId) REFERENCES dbo.ChucVus(Id) ON DELETE CASCADE
);

IF NOT EXISTS (SELECT 1 FROM dbo.PhongBans)
BEGIN
    INSERT INTO dbo.PhongBans(MaPhongBan, TenPhongBan, IsDeleted) VALUES
    (N'PB001', N'Ban Giám đốc', 0),
    (N'PB002', N'Phòng Nhân sự', 0),
    (N'PB003', N'Phòng Công nghệ', 0);
END;
IF NOT EXISTS (SELECT 1 FROM dbo.ChucVus)
BEGIN
    INSERT INTO dbo.ChucVus(MaChucVu, TenChucVu, LuongCoBan, LuongDongBaoHiem, IsDeleted) VALUES
    (N'CV001', N'Giám đốc', 30000000, 20000000, 0),
    (N'CV002', N'Trưởng phòng', 20000000, 15000000, 0),
    (N'CV003', N'Nhân viên', 12000000, 8000000, 0);
END;
IF NOT EXISTS (SELECT 1 FROM dbo.CaLamViecs)
    INSERT INTO dbo.CaLamViecs(TenCa, GioBatDau, GioKetThuc, ThoiGianCho, IsActive)
    VALUES(N'Hành chính', '08:00:00', '17:00:00', 15, 1);
GO
