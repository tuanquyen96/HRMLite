/* CHI XOA DU LIEU TEST CO MA NHAN VIEN BAT DAU BANG PERF7-. */
SET NOCOUNT ON;

DELETE ctc
FROM dbo.ChiTietChamCongs AS ctc
INNER JOIN dbo.BangCongs AS bc ON bc.Id = ctc.BangCongId
INNER JOIN dbo.NhanViens AS nv ON nv.Id = bc.NhanVienId
WHERE nv.MaNhanVien LIKE N'PERF7-%';

DELETE bc
FROM dbo.BangCongs AS bc
INNER JOIN dbo.NhanViens AS nv ON nv.Id = bc.NhanVienId
WHERE nv.MaNhanVien LIKE N'PERF7-%';

DELETE llv
FROM dbo.LichLamViecs AS llv
INNER JOIN dbo.NhanViens AS nv ON nv.Id = llv.NhanVienId
WHERE nv.MaNhanVien LIKE N'PERF7-%';

DELETE np
FROM dbo.NghiPheps AS np
INNER JOIN dbo.NhanViens AS nv ON nv.Id = np.NhanVienId
WHERE nv.MaNhanVien LIKE N'PERF7-%';

DELETE hd
FROM dbo.HopDongs AS hd
INNER JOIN dbo.NhanViens AS nv ON nv.Id = hd.NhanVienId
WHERE nv.MaNhanVien LIKE N'PERF7-%';

DELETE lh
FROM dbo.ThongTinLienHes AS lh
INNER JOIN dbo.NhanViens AS nv ON nv.Id = lh.NhanVienId
WHERE nv.MaNhanVien LIKE N'PERF7-%';

DELETE bcaps
FROM dbo.BangCaps AS bcaps
INNER JOIN dbo.NhanViens AS nv ON nv.Id = bcaps.NhanVienId
WHERE nv.MaNhanVien LIKE N'PERF7-%';

DELETE bh
FROM dbo.BaoHiems AS bh
INNER JOIN dbo.NhanViens AS nv ON nv.Id = bh.NhanVienId
WHERE nv.MaNhanVien LIKE N'PERF7-%';

DELETE ct
FROM dbo.ChiTietBangLuongs AS ct
INNER JOIN dbo.NhanViens AS nv ON nv.Id = ct.NhanVienId
WHERE nv.MaNhanVien LIKE N'PERF7-%';

DELETE nv
FROM dbo.NhanViens AS nv
WHERE nv.MaNhanVien LIKE N'PERF7-%';
