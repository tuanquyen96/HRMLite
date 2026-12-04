# HRM Lite – Tuần 4 và Tuần 5

## Các chức năng MVC đã tích hợp

- Chấm công: `/ChamCong` – Check-in, Check-out theo lịch làm việc, nhận diện đi trễ/về sớm.
- Nghỉ phép: `/NghiPhep` – tạo đơn, xem trạng thái, HR/Manager/Admin duyệt hoặc từ chối.
- Ca làm việc: `/CaLamViec` – HR/Admin quản lý ca.
- Lịch làm việc: `/LichLamViec` – HR/Manager/Admin phân ca theo ngày.
- Bảng lương: `/BangLuong` – HR/Admin tính lương tháng, xem chi tiết và chốt bảng lương.

## Web API

- `POST /api/attendance/checkin`
- `POST /api/attendance/checkout`
- `GET /api/leave-requests`
- `POST /api/leave-requests`
- `PUT /api/leave-requests/{id}/approve`
- `POST /api/payrolls/calculate`
- `GET /api/reports/dashboard`
- `GET /api/security/csrf`

API dùng Cookie Authentication và antiforgery token. Các API ghi dữ liệu cần gửi header `X-CSRF-TOKEN` lấy từ `/api/security/csrf`.

## Swagger

Swagger được bật trong môi trường Development tại `/swagger`.

## ReactJS Dashboard

Mở terminal tại thư mục `HRMLite/ClientApp` và chạy:

```bash
npm install
npm run build
```

Sau khi build, Vite tạo tài nguyên trong `HRMLite/wwwroot/react`; trang Dashboard MVC tải bundle từ thư mục này. Khi phát triển giao diện có thể chạy `npm run dev`.

## Unit Test

Trong Visual Studio mở Test Explorer và chạy toàn bộ tests trong `HRMLite.Tests`, hoặc dùng:

```bash
dotnet test HRMLite.sln
```

## Chạy ứng dụng

1. Mở `HRMLite.sln`.
2. Kiểm tra `ConnectionStrings:DefaultConnection` trong `HRMLite/appsettings.json`.
3. Restore NuGet packages.
4. Build Solution.
5. Chạy project `HRMLite`.

Lưu ý: Các mức BHXH, BHYT, thuế TNCN, OT và khấu trừ đi trễ/về sớm đọc từ cấu hình `Payroll` trong `appsettings.json`; cần đối chiếu quy định và yêu cầu môn học trước khi demo chính thức.
