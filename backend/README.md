# Backend

Phần nghiệp vụ và dữ liệu, dùng chung cho web và ứng dụng WinForms trong [`frontend/`](../frontend/README.md).

| Project | Trách nhiệm | Phụ thuộc |
|---|---|---|
| `src/SportsCourtBooking.Domain` | Thực thể và enum | Không |
| `src/SportsCourtBooking.Application` | DTO, interface của service, quy tắc đặt sân, đánh giá, voucher (`Rules/`) | Domain |
| `src/SportsCourtBooking.Infrastructure` | `AppDbContext`, migration, băm mật khẩu, cài đặt service | Application, Domain |
| `tests/SportsCourtBooking.Tests` | Test xUnit, xem [README của tests](tests/README.md) | Cả ba |

- Migration EF Core nằm ở `src/SportsCourtBooking.Infrastructure/Data/Migrations/` và tự chạy khi web khởi động.
- Ràng buộc riêng của PostgreSQL, ví dụ `EXCLUDE` chống đặt trùng giờ, nằm trong các file `Data/*SchemaExtensions.cs`.
- Mô hình dữ liệu: [diagrams/ERD.md](../diagrams/ERD.md).

Cách build, chạy và kiểm thử nằm trong [README chính](../README.md).
