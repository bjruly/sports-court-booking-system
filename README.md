# Sân Nhà: hệ thống đặt sân thể thao

Website tìm và đặt sân cầu lông, bóng đá, tennis, pickleball theo giờ, kèm khu quản lý cho chủ sân và ứng dụng Windows cho quản trị viên.

Dự án bắt đầu từ đồ án môn **Ngôn ngữ lập trình C#** (Trường Đại học Sài Gòn, giảng viên hướng dẫn TS. Đỗ Như Tài, Nhóm 9). Học kì đã kết thúc và đồ án đã nộp. **Code trên nhánh `main` hiện nay là phần phát triển tiếp sau học kì, nên không còn giống hoàn toàn với báo cáo.**

## Bản nộp học kì và phần phát triển tiếp

| | Bản nộp học kì | Phát triển tiếp sau học kì |
|---|---|---|
| Thời gian | Đến hết tháng 11/2026 | Từ ngày 09/12/2026 |
| Mốc trong git | Commit `8f5624d` trở về trước | Commit `b2965fb` trở đi |
| Tài liệu | Báo cáo, slide, use case và thiết kế màn hình trong [`docs/`](docs/README.md), giữ nguyên như lúc nộp | README này, [TechStack.md](TechStack.md) và [ERD](diagrams/ERD.md) |

Những phần được làm **sau** học kì, không có trong báo cáo:

- Tách mã nguồn thành `frontend/` và `backend/`, vẽ lại ERD theo code thực tế.
- Thiết kế lại giao diện khách hàng: trang chủ tổng quan, tông xanh lá, font Manrope.
- Làm mới trang chọn giờ: lưới Sáng/Chiều/Tối, làm nổi giờ cao điểm, dải 7 ngày, bảng so sánh giờ trống giữa các sân cùng cơ sở, thanh tóm tắt cố định trên điện thoại.
- Giữ giờ đã chọn khi đổi ngày, đổi sân hoặc quay lại từ trang xem lại. Nếu một giờ vừa có người đặt, hệ thống giữ phần còn hợp lệ và báo rõ giờ bị mất.
- Sửa lỗi tìm kiếm ẩn cả cơ sở khi chỉ một sân của cơ sở đó bận.
- Cải thiện khả năng tiếp cận: điều hướng bằng bàn phím, độ tương phản, vùng chạm trên điện thoại.

Muốn xem đúng code lúc nộp:

```bash
git checkout 8f5624d
```

## Thành viên

- 3124411038 - Trần Lê Gia Bảo (nhóm trưởng)
- 3124411245 - Huỳnh Nhật Quang
- 3124411261 - Đào Hữu Tài

Danh sách thành viên và phân công đầy đủ của đồ án học kì được ghi trong [báo cáo đã nộp](docs/BaoCao_Nhom9_DatSanTheThao.docx).

## Chức năng

| Người dùng | Nơi dùng | Làm được gì |
|---|---|---|
| Khách hàng | Web | Tìm sân theo môn, khu vực, ngày, giờ, giá; xem lịch trống; đặt tối đa 4 giờ liền nhau, trước tối đa 30 ngày; áp voucher; thanh toán mô phỏng; xem và hủy đơn; đánh giá sau khi chơi |
| Chủ sân | Web, `/Owner` | Quản lý cơ sở, sân, giá cao điểm, voucher; xem lịch tuần; đặt hộ khách vãng lai; check-in; xử lý hoàn tiền; phản hồi đánh giá; xem doanh thu |
| Nhân viên | Web, `/Booking` | Xem, xác nhận và hủy đơn |
| Quản trị viên | WinForms | Thống kê, lịch đặt theo ngày, khách hàng, chủ sân, duyệt cơ sở, danh mục, đánh giá vi phạm, theo dõi hoàn tiền, báo cáo, lịch sử thao tác |

Quy tắc đặt sân chính:

- Sân mở cửa 06:00–22:00, mỗi khung dài 1 giờ, tính theo giờ Việt Nam.
- Giờ cao điểm mặc định từ 17:00, phụ thu 50.000₫/giờ. Chủ sân chỉnh được cho từng sân.
- Đơn chưa thanh toán giữ chỗ 10 phút, quá hạn thì tự nhả giờ.
- PostgreSQL chặn hai đơn trùng giờ trên cùng một sân, kể cả khi hai người bấm cùng lúc.

**Giới hạn hiện tại:** thanh toán và hoàn tiền chỉ là mô phỏng, không có giao dịch thật. Chưa gửi email/SMS, chưa tích hợp bản đồ và chưa khóa tài khoản khi nhập sai mật khẩu nhiều lần.

## Công nghệ

.NET 8, ASP.NET Core MVC (Razor), Windows Forms, Entity Framework Core 8, PostgreSQL 16, xUnit, Docker Compose. Giải thích chi tiết về kiến trúc và cách chống đặt trùng nằm trong [TechStack.md](TechStack.md).

## Chạy bằng Docker

Cách này chạy web, PostgreSQL và pgAdmin. Bạn chỉ cần [Docker Desktop](https://www.docker.com/products/docker-desktop/) (Windows cần WSL 2), không cần cài .NET hay PostgreSQL.

1. Mở Docker Desktop và đợi hiện **Engine running**.
2. Mở terminal tại thư mục gốc của dự án, nơi có `docker-compose.yml`, rồi tạo file `.env`:

   ```powershell
   cp .env.example .env
   ```

3. Mở `.env`, đặt `POSTGRES_PASSWORD` và `PGADMIN_PASSWORD`. Không dùng các ký tự `;` `=` `$`.
4. Chạy:

   ```bash
   docker compose up --build
   ```

5. Khi log hiện `Database đã sẵn sàng.`, mở <http://localhost:5101>. Lần đầu, ứng dụng tự tạo bảng và dữ liệu mẫu.

### Tài khoản mẫu

Chỉ dùng để thử trên máy của bạn.

| Vai trò | Email | Mật khẩu | Đăng nhập ở |
|---|---|---|---|
| Khách hàng | `khachhang@gmail.com` | `Customer@123` | Web |
| Chủ sân | `chusan@sportscourt.vn` | `Owner@123` | Web |
| Quản trị viên | `admin@sportscourt.vn` | `Admin@123` | WinForms |

### Lệnh thường dùng

| Mục đích | Lệnh |
|---|---|
| Chạy nền | `docker compose up -d` |
| Chạy lại sau khi sửa code | `docker compose up --build` |
| Xem log của web | `docker compose logs -f web` |
| Dừng, giữ dữ liệu | `docker compose down` |
| Dừng và **xóa sạch database** | `docker compose down -v` |

### Xem database bằng pgAdmin

Mở <http://localhost:5050>, đăng nhập bằng `PGADMIN_EMAIL` và `PGADMIN_PASSWORD` trong `.env`. Chọn **Servers → Register → Server**, tab **Connection** điền host `db`, port `5432`, cùng database, user và mật khẩu PostgreSQL trong `.env`.

Công cụ cài trên máy như DBeaver thì dùng host `localhost`. Tên bảng phải đặt trong dấu nháy kép, ví dụ `SELECT * FROM "Courts";`.

## Chạy ứng dụng quản trị WinForms

Cần Windows và .NET 8 SDK. PostgreSQL trong Docker phải đang chạy, và web đã khởi động ít nhất một lần để tạo bảng. Ứng dụng tự đọc mật khẩu từ `.env`:

```powershell
docker compose up -d
dotnet run --project frontend/SportsCourtBooking.Desktop
```

Xem thêm [README của Desktop](frontend/SportsCourtBooking.Desktop/README.md).

## Chạy web bằng .NET SDK

Dùng khi muốn sửa code mà không build lại container. Cần .NET 8 SDK:

```powershell
docker compose up -d db
$env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=sportscourt;Username=postgres;Password=<mật khẩu trong .env>"
dotnet run --project frontend/SportsCourtBooking.Web --launch-profile http
```

Mở <http://localhost:5000>.

## Kiểm thử

```powershell
dotnet test SportsCourtBooking.sln
```

Ba test cần PostgreSQL sẽ tự bỏ qua. Để chạy cả ba, bật database rồi dùng `.\backend\tests\Run-PostgresTests.ps1 -All`. Script tạo một database tạm riêng và xóa nó khi xong. Chi tiết trong [README của tests](backend/tests/README.md).

## Cấu trúc thư mục

```text
.
├── frontend/
│   ├── SportsCourtBooking.Web/             # Web cho khách hàng, chủ sân, nhân viên
│   │   ├── Controllers/
│   │   ├── Models/                         # ViewModel
│   │   ├── Services/                       # Tác vụ nền cho đơn quá hạn
│   │   ├── Views/
│   │   └── wwwroot/                        # CSS, JavaScript, font
│   └── SportsCourtBooking.Desktop/         # WinForms cho quản trị viên
├── backend/
│   ├── src/
│   │   ├── SportsCourtBooking.Domain/          # Thực thể, enum
│   │   ├── SportsCourtBooking.Application/     # DTO, interface, quy tắc đặt sân
│   │   └── SportsCourtBooking.Infrastructure/  # EF Core, migration, service
│   └── tests/                              # xUnit và script test PostgreSQL
├── diagrams/                               # ERD, C4, workflow, use case, wireframe
├── docs/                                   # Tài liệu đã nộp cuối học kì
├── SportsCourtBooking.sln
├── Dockerfile
├── docker-compose.yml
├── .env.example                            # Mẫu cấu hình, chép thành .env
└── TechStack.md
```

## Thay đổi database

Sau khi sửa thực thể, tạo migration mới (cần `dotnet-ef` phiên bản 8):

```bash
dotnet ef migrations add TenThayDoi --project backend/src/SportsCourtBooking.Infrastructure --startup-project frontend/SportsCourtBooking.Web --output-dir Data/Migrations
```

Ứng dụng tự áp dụng migration khi khởi động. Hãy sao lưu database trước khi nâng cấp, và cập nhật [ERD](diagrams/README.md) cho khớp.

## Xử lý sự cố

- **Docker báo `Wsl/Service/CreateInstance/CreateVm/HCS/ERROR_FILE_NOT_FOUND`:** WSL không tìm thấy file cần để khởi động, thường do bản cài WSL thiếu file. Tải file `.msi` x64 mới nhất từ [github.com/microsoft/WSL/releases](https://github.com/microsoft/WSL/releases), cài lại rồi khởi động lại máy. Dữ liệu Docker không bị xóa.
- **Web báo sai mật khẩu database:** `POSTGRES_PASSWORD` chỉ có tác dụng khi tạo database lần đầu. Hãy đặt lại mật khẩu cũ trong `.env`. `docker compose down -v` cũng hết lỗi nhưng sẽ xóa toàn bộ dữ liệu.
- **Cổng 5101, 5432 hoặc 5050 đang bận:** đổi số cổng ở giữa trong mục `ports` của `docker-compose.yml`, ví dụ `"127.0.0.1:5102:8080"`.
- **Mở web từ điện thoại cùng Wi-Fi:** mặc định các cổng chỉ mở trên máy đang chạy. Muốn thử trên điện thoại, tạm đổi cổng của `web` thành `"0.0.0.0:5101:8080"` rồi mở `http://<địa chỉ IP của máy>:5101`.
- **Không commit file `.env`.** File này đã nằm trong `.gitignore`.
