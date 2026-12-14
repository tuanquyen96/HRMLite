# Báo cáo kết quả kiểm thử – Tuần 7 (mẫu ghi nhận)

## 1. Thông tin đợt kiểm thử

- Dự án: HRM Lite – Nhóm 3, DT13
- Phiên bản source: ______________________________
- Người kiểm thử: ________________________________
- Ngày kiểm thử: _________________________________
- Môi trường: Windows ____ / .NET 9 ____ / SQL Server ____

## 2. Kết quả Unit Test

- Tổng số test tự động trong source: **34**.
- Số Passed: ______
- Số Failed: ______
- Số Skipped: ______
- Lệnh thực hiện: `dotnet test HRMLite.sln --logger "console;verbosity=normal"`
- Đường dẫn log/ảnh Test Explorer: __________________________

Chỉ điền kết quả sau khi chạy thật trên máy có .NET 9 SDK.

## 3. Kiểm thử thủ công

- Tổng test case thực hiện: ______ / 34
- Passed: ______
- Failed: ______
- Blocked: ______
- Các test chưa thực hiện và lý do: __________________________

## 4. Kiểm tra bảo mật

- SQL Injection: __________________________
- XSS: ___________________________________
- CSRF: __________________________________
- Phân quyền/IDOR: ________________________
- Upload file: ____________________________
- Khóa đăng nhập: _________________________

Đính kèm ảnh/log bằng chứng: _______________________________

## 5. Kiểm tra hiệu năng

- Số hồ sơ dữ liệu thử: ___________________
- Kịch bản đo: ____________________________
- Lần 1: ______ giây
- Lần 2: ______ giây
- Lần 3: ______ giây
- Median: ______ giây
- So với mục tiêu dưới 3 giây: Đạt / Không đạt / Chưa đo
- Máy và cấu hình SQL Server: ______________________________

## 6. Lỗi phát hiện và xử lý

| ID lỗi | Mô tả | Mức độ | Cách xử lý | Kết quả kiểm tra lại |
|---|---|---|---|---|
| BUG-01 |  |  |  |  |
| BUG-02 |  |  |  |  |
| BUG-03 |  |  |  |  |

## 7. Kết luận

Chỉ kết luận mức độ hoàn thành dựa trên test case, log, ảnh chụp và kết quả đo đã thực hiện. Không ghi “đạt 100%” nếu còn test chưa chạy hoặc lỗi chưa được xác nhận đã sửa.
