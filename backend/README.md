# Backend

Phần nghiệp vụ và dữ liệu của hệ thống, theo modular monolith và phân lớp. Giao diện nằm ở [`../frontend/`](../frontend/README.md); hai phần được gom trong `SportsCourtBooking.sln` ở thư mục gốc.

## Thư mục và file liên quan

- `src/SportsCourtBooking.Application/`: điều phối nghiệp vụ và use case.
- `src/SportsCourtBooking.Domain/`: thực thể, quy tắc và khái niệm miền.
- `src/SportsCourtBooking.Infrastructure/`: tích hợp PostgreSQL, EF Core và dịch vụ ngoài.
- `tests/SportsCourtBooking.Tests/`: project kiểm thử xUnit.

## Chạy và kiểm tra

Cài .NET 8 SDK, sau đó chạy các lệnh từ thư mục gốc repository:

```powershell
dotnet restore SportsCourtBooking.sln
dotnet build SportsCourtBooking.sln
dotnet test SportsCourtBooking.sln
dotnet run --project frontend/SportsCourtBooking.Web
dotnet run --project frontend/SportsCourtBooking.Desktop
```

Web hiện có prototype Razor cho tìm sân, chọn giờ, xem lại và các màn hình tài khoản. Dữ liệu sân/giá là mẫu; Identity, PostgreSQL và tạo booking thực chưa được kết nối. Project xUnit đã được tạo nhưng hiện chưa có test case.
