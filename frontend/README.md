# Frontend

Hai ứng dụng giao diện, cùng gọi service trong [`backend/`](../backend/README.md).

- `SportsCourtBooking.Web/`: ASP.NET Core MVC cho khách hàng, chủ sân và nhân viên.
- `SportsCourtBooking.Desktop/`: Windows Forms cho quản trị viên, xem [README của Desktop](SportsCourtBooking.Desktop/README.md).

CSS của web trong `SportsCourtBooking.Web/wwwroot/css/`:

| File | Dùng cho |
|---|---|
| `site.css` | Nền chung |
| `user-theme.css` | Giao diện khách hàng (`_Layout.cshtml`) |
| `booking-flow.css` | Luồng đặt sân: chọn sân, chọn giờ, xem lại |
| `admin-dark.css` | Khu chủ sân (`_AdminLayout.cshtml`) |

Cách chạy nằm trong [README chính](../README.md).
