# Kế hoạch kiểm thử và hoàn thiện – Tuần 7

## Mục tiêu

Kiểm tra các phân hệ đã triển khai, ghi nhận lỗi, hoàn thiện bảo mật cơ bản, kiểm tra hiệu năng và chuẩn bị bản chạy thử để bàn giao.

## Phạm vi

- Tài khoản, đăng nhập và phân quyền.
- Quản lý nhân viên, phòng ban, chức vụ.
- Ca làm, lịch làm, chấm công.
- Nghỉ phép và quy trình duyệt.
- Tính/chốt bảng lương.
- API, chống CSRF và hiển thị dữ liệu.
- Đo hiệu năng với 1.000 hồ sơ nhân viên.

## Sản phẩm trong source

1. `HRMLite.Tests`: 34 kiểm thử tự động cho AttendanceService, LeaveService và PayrollService.
2. `TEST_CASES_TUAN7.csv`: sổ test case, kết quả thực tế để trống để nhóm ghi sau khi chạy.
3. `KIEM_TRA_BAO_MAT_TUAN7.md`: checklist rà soát code và kịch bản kiểm thử bảo mật thủ công.
4. `SQL_SEED_1000_NHAN_VIEN.sql` và `SQL_CLEANUP_1000_NHAN_VIEN.sql`: dữ liệu thử nghiệm hiệu năng có thể thêm/xóa bằng SQL Server.
5. `BAO_CAO_KET_QUA_TUAN7.md`: mẫu ghi số liệu kiểm thử, lỗi và kết quả xử lý.

## Cách thực hiện

1. Mở `HRMLite.sln` trong Visual Studio.
2. Restore packages và Rebuild Solution.
3. Mở Test Explorer, chạy toàn bộ test trong `HRMLite.Tests`.
4. Ghi lại kết quả thực tế vào CSV. Không đánh dấu Passed nếu chưa chạy.
5. Tạo database thử nghiệm riêng; chạy script seed 1.000 nhân viên; đo danh sách nhân viên và API sau một lần warm-up, lặp ít nhất 3 lần, ghi median.
6. Chạy các kịch bản bảo mật thủ công trên môi trường local/test, không thử trên hệ thống bên ngoài.
7. Sửa lỗi, chạy lại toàn bộ test, publish thử.
8. Cập nhật báo cáo tuần 7 và commit mã nguồn.

## Tiêu chí nghiệm thu

- Tối thiểu 30 test case được thực hiện và có kết quả thực tế.
- Ghi nhận rõ test Passed/Failed/Blocked và lỗi liên quan.
- Có kết quả đo hiệu năng trên SQL Server thật; so sánh với mục tiêu dưới 3 giây theo kế hoạch.
- Có bằng chứng kiểm tra quyền truy cập, CSRF, XSS và SQL injection.
- Có README và chạy thử bản publish.
- Không tuyên bố đạt khi chưa có log hoặc bằng chứng.

## Giới hạn hiện tại

Các test dùng EF Core InMemory chỉ kiểm tra logic Service; chúng không đại diện cho SQL Server thật và không chứng minh thời gian phản hồi. Build/test phải được chạy trên máy có .NET 9 SDK; kết quả chưa được điền sẵn trong bộ source này.
