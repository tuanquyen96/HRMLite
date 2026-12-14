# HRM Lite ReactJS (Vite)

## Yêu cầu

- Node.js LTS.
- Backend ASP.NET Core đang chạy tại `https://localhost:63559` theo `Properties/launchSettings.json`.

## Cài đặt và chạy giao diện phát triển

```bash
npm install
npm run dev
```

Vite chạy tại cổng 5173 và proxy các request `/api` đến Backend `https://localhost:63559`. Nếu backend dùng cổng khác, cập nhật `server.proxy` trong `vite.config.js`.

## Build để ASP.NET Core phục vụ

```bash
npm run build
```

Kết quả được ghi vào `../wwwroot/react`. Trang `/Home/Dashboard` sử dụng các file build tại đây.

React sử dụng Cookie đăng nhập của ASP.NET Core và lấy Antiforgery token từ `GET /api/security/csrf` trước khi gửi request thay đổi dữ liệu.
