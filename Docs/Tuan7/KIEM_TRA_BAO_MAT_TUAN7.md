# Rà soát bảo mật HRM Lite – Tuần 7

Phạm vi rà soát này là đọc mã nguồn tĩnh của bản dự án được gửi. Nó không phải chứng nhận OWASP và không thay thế kiểm thử động.

## Kết quả rà soát mã nguồn

| Hạng mục | Nhận xét từ source | Trạng thái |
|---|---|---|
| SQL Injection | Các truy vấn ứng dụng được triển khai bằng LINQ/EF Core; không tìm thấy lệnh `FromSqlRaw`, `ExecuteSqlRaw` hoặc `SqlQueryRaw` trong thư mục HRMLite | Đã rà soát tĩnh; vẫn cần thử dữ liệu đầu vào khi chạy |
| XSS | Razor view hiển thị biến bằng biểu thức Razor thông thường; không tìm thấy `Html.Raw` trong source được rà soát | Đã rà soát tĩnh; cần thử payload ở các form thực tế |
| CSRF MVC | Các POST MVC có `ValidateAntiForgeryToken`; Form Tag Helper có mặt trong `_ViewImports.cshtml` | Đã rà soát tĩnh |
| CSRF API | Các API thay đổi dữ liệu áp dụng `AutoValidateAntiforgeryToken`; React lấy token từ `/api/security/csrf` | Đã rà soát tĩnh; cần test token thiếu/sai |
| Phân quyền | Controller nhân viên, bảng lương, ca làm, API được gắn `Authorize`/role | Đã rà soát tĩnh; cần chạy bằng tài khoản Employee/HR/Manager/Admin |
| Đăng nhập | `PasswordSignInAsync` bật lockout khi thất bại; cấu hình tối đa 5 lần thử | Đã rà soát tĩnh |
| Return URL | Đăng nhập chỉ redirect khi `Url.IsLocalUrl(returnUrl)` | Đã rà soát tĩnh |
| Upload ảnh | Giới hạn 2 MB, allowlist JPG/JPEG/PNG/WEBP, kiểm tra chữ ký file và tên lưu ngẫu nhiên | Đã bổ sung; cần kiểm thử upload thực tế |
| Over-posting nhân viên | Create đặt lại trường quản trị; Edit chỉ gán các trường cho phép thay vì `Update(model)` toàn bộ entity | Đã bổ sung; cần kiểm thử HTTP thực tế |
| Cookie | HttpOnly và SameSite Lax; SecurePolicy dùng SameAsRequest trong Development và Always ngoài Development | Đã rà soát tĩnh |
| HTTPS/HSTS | Có HTTPS redirection và HSTS ngoài Development | Đã rà soát tĩnh |
| Swagger | Chỉ bật khi Development | Đã rà soát tĩnh |

## Kịch bản kiểm thử bảo mật thủ công

| ID | Kịch bản | Kết quả mong đợi | Trạng thái |
|---|---|---|---|
| SEC01 | Thử chuỗi SQL Injection ở ô tìm kiếm/đăng nhập | Không thực thi SQL ngoài dự kiến, không truy cập trái phép | Chưa chạy |
| SEC02 | Nhập chuỗi HTML/JavaScript ở trường họ tên/lý do | Nội dung được encode, không thực thi script | Chưa chạy |
| SEC03 | POST MVC thiếu antiforgery token | Yêu cầu bị từ chối | Chưa chạy |
| SEC04 | POST API thiếu hoặc token CSRF sai | Yêu cầu bị từ chối | Chưa chạy |
| SEC05 | Employee truy cập `/NhanVien` và `/BangLuong` | Bị từ chối | Chưa chạy |
| SEC06 | Employee gọi `GET /api/employees` | Bị từ chối | Chưa chạy |
| SEC07 | Employee thử xem dữ liệu công/nghỉ phép của người khác | Không trả dữ liệu người khác | Chưa chạy |
| SEC08 | Thử tải file .exe đổi tên thành .jpg | Bị từ chối do chữ ký file không đúng | Chưa chạy |
| SEC09 | Tải ảnh vượt 2 MB | Bị từ chối | Chưa chạy |
| SEC10 | Đăng nhập sai liên tục | Tài khoản bị khóa tạm theo Identity | Chưa chạy |
| SEC11 | Đăng nhập với ReturnUrl ngoài website | Không redirect ra trang ngoài | Chưa chạy |
| SEC12 | Kiểm tra cookie trên môi trường HTTPS không phải Development | Cookie có Secure, HttpOnly và SameSite phù hợp | Chưa chạy |

## Các thay đổi bảo mật đã thực hiện trong source tuần 7

- Giới hạn trang danh sách nhân viên không nhận page âm.
- Giảm rủi ro over-posting trong tạo/sửa nhân viên bằng cách chỉ cập nhật trường được phép.
- Kiểm tra chữ ký file ảnh bên cạnh phần mở rộng và giới hạn dung lượng.
- Dùng cookie Secure trong môi trường không phải Development.
- Thêm thông báo lỗi upload rõ ràng.

## Điều chưa thể kết luận

Chưa có bằng chứng chạy penetration test, chưa có báo cáo DAST/SAST, chưa đo code coverage, chưa đo tải trên SQL Server thật. Vì vậy không được ghi rằng hệ thống đã đạt chuẩn OWASP hoặc đã vượt kiểm thử bảo mật chỉ dựa trên rà soát tĩnh này.
