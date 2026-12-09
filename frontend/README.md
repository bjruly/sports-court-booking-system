# Frontend

Tầng giao diện của hệ thống. Cả hai ứng dụng gọi chung service trong `../backend/src/`.

- `SportsCourtBooking.Web/`: ASP.NET Core MVC cho khách hàng, chủ sân và nhân viên.
- `SportsCourtBooking.Desktop/`: Windows Forms cho quản trị viên.

Chạy từ thư mục gốc repository:

```powershell
dotnet run --project frontend/SportsCourtBooking.Web
dotnet run --project frontend/SportsCourtBooking.Desktop
```