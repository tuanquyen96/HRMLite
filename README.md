# HRM Lite – Nhóm 3, DT13

Hệ thống quản lý nhân sự xây dựng bằng ASP.NET Core MVC, Entity Framework Core, SQL Server, ASP.NET Core Identity và ReactJS (Vite).

## 1. Yêu cầu môi trường

- .NET 9 SDK.
- SQL Server hoặc SQL Server LocalDB.
- Visual Studio 2022 có workload ASP.NET and web development, hoặc VS Code.
- Node.js LTS và npm nếu cần build ReactJS.

## 2. Cấu hình cơ sở dữ liệu

Mở `HRMLite/appsettings.json` và kiểm tra `ConnectionStrings:DefaultConnection`. Cấu hình mặc định hiện dùng SQL Server LocalDB:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=HRMLiteDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  }
}
```

Nếu dùng SQL Server instance khác, thay `Server` bằng instance của máy. Không đưa mật khẩu SQL Server hoặc thông tin bí mật vào Git. Dùng User Secrets hoặc biến môi trường cho thông tin riêng.

Ứng dụng gọi `DbInitializer.SeedAsync` lúc khởi động; hàm này chạy các EF Core migration hiện có và tạo các vai trò/dữ liệu mẫu cần thiết. Không xóa thư mục `Migrations` khi cập nhật database.

## 3. Khôi phục và chạy Backend

Mở Terminal tại thư mục chứa `HRMLite.sln`:

```powershell
dotnet restore HRMLite.sln
dotnet build HRMLite.sln
dotnet run --project HRMLite/HRMLite.csproj
```

Mở URL HTTPS được in trong Terminal hoặc URL cấu hình trong `HRMLite/Properties/launchSettings.json`.

Trong môi trường Development, Swagger UI có tại `/swagger`. Swagger bị tắt ở môi trường không phải Development.

## 4. Build ReactJS Dashboard

```powershell
cd HRMLite/ClientApp
npm install
npm run build
```

Vite build tài nguyên vào `HRMLite/wwwroot/react`. Sau đó chạy lại ứng dụng ASP.NET Core và mở Dashboard bằng tài khoản có quyền HR hoặc Admin.

Để chạy Vite ở chế độ phát triển:

```powershell
npm run dev
```

Kiểm tra `ClientApp/vite.config.js` nếu cổng HTTPS Backend trên máy khác với cấu hình proxy hiện tại.

## 5. Chạy Unit Test

Tại thư mục chứa Solution:

```powershell
dotnet test HRMLite.sln --logger "console;verbosity=normal"
```

Các test Service dùng EF Core InMemory để kiểm tra logic nghiệp vụ. Chúng không thay thế kiểm thử tích hợp với SQL Server, kiểm thử giao diện, kiểm thử bảo mật hoặc đo hiệu năng thật.

## 6. Chức năng hiện có

- Đăng nhập/đăng xuất bằng ASP.NET Core Identity và phân vai trò.
- Quản lý hồ sơ nhân viên, phòng ban, chức vụ.
- Quản lý ca làm và lịch làm việc.
- Check-in/Check-out, theo dõi trạng thái chấm công.
- Tạo, duyệt và từ chối đơn nghỉ phép.
- Tính và chốt bảng lương.
- API chấm công, nghỉ phép, tính lương, danh sách nhân viên và Dashboard.
- ReactJS Dashboard kết nối Backend API.

Danh sách chi tiết các kiểm thử tuần 7 xem tại `Docs/Tuan7/`.

## 7. Tài khoản demo

Tài khoản demo được seed trong `HRMLite/Data/DbInitializer.cs`. Chỉ sử dụng cho môi trường học tập/local. Hãy đổi mật khẩu và chuyển sang cấu hình bí mật trước khi triển khai công khai. Không commit file `account.txt` hoặc thông tin mật khẩu riêng.

## 8. Publish thử nghiệm

```powershell
dotnet publish HRMLite/HRMLite.csproj -c Release -o publish
```

Chạy thử bản publish trên máy đích, kiểm tra connection string, migration, đăng nhập, các vai trò, chấm công, nghỉ phép, bảng lương và API trước khi nghiệm thu. Đây là hướng dẫn publish; nhóm cần tự chạy và ghi kết quả thực tế vào báo cáo tuần 7.

## 9. Lưu ý trước khi triển khai thật

- Kiểm tra lại tỷ lệ BHXH, BHYT, thuế, OT và khấu trừ theo quy định/đề bài; không dùng mặc định 0 làm cấu hình production.
- Thay mật khẩu demo, dùng HTTPS, cấu hình secrets qua môi trường.
- Chỉ bật Swagger ở môi trường Development.
- Thực hiện kiểm thử SQL Server và phân quyền bằng các tài khoản có vai trò khác nhau.
- Không tuyên bố đạt ngưỡng hiệu năng hoặc coverage nếu chưa đo bằng môi trường kiểm thử thực tế.
