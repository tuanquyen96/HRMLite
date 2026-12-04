# HRM Lite ReactJS (Vite)

- `npm install`
- Chỉnh proxy trong `vite.config.js` đúng cổng HTTPS của ASP.NET Core (mặc định mẫu `https://localhost:7001`).
- Chạy `npm run dev`.
- Build bằng `npm run build`.

SPA dùng chung Cookie đăng nhập của ASP.NET Core và lấy Antiforgery token tại `GET /api/security/csrf` trước khi gửi POST.
