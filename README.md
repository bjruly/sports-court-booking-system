# Hệ thống đặt sân thể thao

Đồ án môn học **Ngôn ngữ lập trình C#**, xây dựng hệ thống đặt sân thể thao trực tuyến gồm trang web cho khách hàng, chủ sân, nhân viên và ứng dụng WinForms cho quản trị viên.

- **Giảng viên hướng dẫn:** TS. Đỗ Như Tài
- **Nhóm sinh viên:** 9
  - 3124411038 - Trần Lê Gia Bảo
  - 3124411245 - Huỳnh Nhật Quang
  - 3124411337 - Nguyễn Thanh Tuấn
  - 3124411261 - Đào Hữu Tài
  - 3124411198 - Tô Thành Nhân

## Kiến trúc và công nghệ

> 📄 **Xem tài liệu chi tiết:** [Báo cáo Công nghệ Sử dụng (TechStack.md)](./TechStack.md) để xem phân tích chi tiết về kiến trúc, giải pháp chống đặt trùng, bảo mật và danh mục NuGet packages.

Đây là dự án C# sử dụng **ASP.NET Core MVC + Razor** cho ứng dụng web, tổ chức theo kiến trúc **modular monolith** và các lớp nghiệp vụ. Báo cáo trong `docs/` có khảo sát Next.js/React như một lựa chọn frontend; bộ khung triển khai hiện tại chọn MVC để ứng dụng tập trung vào nền tảng .NET/C#.

- **Ứng dụng web (khách hàng, chủ sân, nhân viên):** ASP.NET Core MVC, Razor và C#.
- **Ứng dụng quản trị viên:** Windows Forms .NET 8, project `SportsCourtBooking.Desktop`, dùng chung service và database với web.
- **Nghiệp vụ:** các lớp Application và Domain bằng C#.
- **Framework hiện tại:** .NET 8 (`net8.0`), EF Core 8 với **PostgreSQL** (Npgsql). Migration EF Core nằm trong `SportsCourtBooking.Infrastructure/Data/Migrations`.
- **Cache/giữ chỗ:** Redis là thành phần tùy chọn theo đề xuất trong báo cáo.
- **Tích hợp dự kiến:** VNPay/MoMo, email/SMS và dịch vụ bản đồ.
- **Triển khai/chạy cục bộ:** Docker và Docker Compose (web + PostgreSQL 16 + pgAdmin).

Solution .NET đã được khởi tạo trong `SportsCourtBooking.sln`, gồm các project Web, Desktop, Application, Domain, Infrastructure và kiểm thử.

## Trạng thái triển khai

- Đã kết nối PostgreSQL: danh sách sân, lịch khung giờ, đăng ký, đăng nhập (cookie, mật khẩu băm PBKDF2) và tạo đơn đặt sân đều lưu/đọc từ database.
- Quy tắc đặt sân nằm tập trung ở `Application/Rules/BookingRules.cs`: giờ mở cửa 06:00–22:00, tối đa 4 giờ liên tiếp, phụ thu cao điểm mặc định 50.000₫/giờ từ 17:00 (có thể cấu hình riêng theo sân), không đặt giờ đã qua (tính theo giờ Việt Nam), chống đặt trùng khi nhiều người bấm cùng lúc.
- Booking `Pending` giữ khung giờ tối đa 10 phút; tác vụ nền quét mỗi 15 giây và chuyển đơn quá hạn sang `Expired`. Các lần kiểm tra lịch cũng hết hạn đơn cũ trước khi xác định tình trạng khung giờ. PostgreSQL dùng ràng buộc `EXCLUDE` với khoảng thời gian nửa mở `[bắt đầu, kết thúc)` để chặn booking `Pending`/`Confirmed` bị trùng trên cùng sân. Khởi động ứng dụng cài `btree_gist` và áp dụng schema theo cách idempotent.
- Đã có: xem, xác nhận và hủy đơn tại trang "Quản lý lịch đặt" trên web (Staff) và màn hình "Lịch đặt theo ngày" trên WinForms (Admin) (hủy thì nhả khung giờ ngay); lưới lịch của khách không còn hiện đơn đã hủy hoặc hết hạn là "đã đặt".
- Đã có khu Quản trị viên trong ứng dụng WinForms: thống kê hệ thống, lịch đặt, khách hàng, chủ sân, duyệt cơ sở, danh mục, đánh giá, theo dõi hoàn tiền và báo cáo. Dashboard `/Admin` trên web đã được gỡ bỏ.
- Đã có dashboard `/Owner`, thống kê lượt đặt và trạng thái theo từng sân/tháng, quản lý cơ sở, sân/đơn, lịch tuần, đặt hộ khách vãng lai, check-in, voucher, đánh giá, báo cáo doanh thu, hồ sơ cá nhân và đổi mật khẩu. Cơ sở mới do Chủ sân tạo ở trạng thái chờ Admin duyệt; chỉ cơ sở đã duyệt và đang hoạt động mới được hiển thị công khai và cho phép tạo booking. Chủ sân có thể gán sân vào cơ sở đang chờ duyệt để chuẩn bị trước khi mở hoạt động. Sân cũ chưa được tự gán để tránh suy đoán sai và có thể gán khi chỉnh sửa. Chỉ xóa được cơ sở chưa có sân liên kết; cần chuyển sân sang cơ sở khác trước khi xóa. Địa chỉ cơ sở được lưu riêng với vị trí cụ thể của từng sân. Chủ sân có thể cập nhật họ tên/số điện thoại; email đăng nhập hiện chỉ xem được. Khi đổi mật khẩu cần nhập mật khẩu hiện tại, mật khẩu mới từ 8 đến 100 ký tự và xác nhận lại mật khẩu. Báo cáo phân biệt giá trị booking đã xác nhận/hoàn thành với Payment đã thu/đã hoàn; Payment đã thu từ đơn hủy/hết hạn được đánh dấu để chủ sân rà soát hoàn tiền. Khách có thể đánh giá một lần cho mỗi booking đã xác nhận sau khi giờ chơi kết thúc; đánh giá có thể được chỉnh sửa. Chủ sân xem đánh giá theo sân và gửi/cập nhật phản hồi. Các đánh giá cũ chưa gắn booking vẫn được giữ để chủ sân xem và phản hồi. Chủ sân cấu hình giờ bắt đầu cao điểm và phụ thu riêng theo sân (mặc định 17:00/+50.000₫ mỗi giờ), đồng thời tạo voucher giảm theo phần trăm hoặc số tiền, thời hạn và giới hạn lượt dùng. Thời hạn voucher được kiểm tra theo ngày khách áp dụng mã, không phải ngày ra sân. Tổng tiền và mức giảm được lưu vào booking, không thay đổi nếu voucher được sửa sau đó. Lượt dùng được nhả khi đơn bị hủy hoặc hết hạn. Có sẵn tài khoản Chủ Sân mẫu để đăng nhập thử.
- Chưa làm: thanh toán, hoàn tiền và hủy đơn do khách tự thực hiện, dashboard quản trị đầy đủ, khóa tài khoản khi nhập sai mật khẩu nhiều lần.

## Tính năng mục tiêu

- Khách hàng tìm kiếm cơ sở và sân, xem lịch trống, đặt sân, thanh toán, hủy đặt và đánh giá.
- Chủ sân quản lý cơ sở, sân, giá, lịch đặt, đặt hộ khách và check-in, voucher và doanh thu.
- Quản trị viên duyệt cơ sở, quản lý người dùng/danh mục và theo dõi thống kê.
- Đơn đặt có cơ chế giữ chỗ tạm thời; thanh toán và trạng thái đơn được đồng bộ theo quy trình nghiệp vụ.

## Trình tự công việc tiếp theo

Thực hiện lần lượt theo các bước phụ thuộc nhau. Chỉ chuyển sang bước tiếp theo khi đầu ra của bước trước đã được rà soát. Sau khi hoàn tất và có lịch sử commit, nhóm cập nhật phần ghi nhận đóng góp dựa trên công việc thực tế.

### Phạm vi MVP đã chốt

- Khách đặt sân trực tuyến cần có tài khoản và đăng nhập; Chủ sân có thể đặt hộ khách tại quầy bằng thông tin liên hệ, không cần tạo tài khoản.
- Luồng MVP: đăng nhập → xem danh sách sân → xem lịch trống và giá → chọn giờ → tạo booking `PENDING`.
- Mỗi khung giờ dài 1 giờ; một booking gồm tối đa 4 khung liên tiếp trên cùng một sân trong cùng ngày.
- Booking `PENDING` chưa phải là booking đã xác nhận hoặc đã thanh toán. Thanh toán thật, hủy/hoàn tiền và các tích hợp ngoài hệ thống nằm ngoài MVP; voucher hiện chỉ điều chỉnh tổng tiền của booking, chưa có quy trình thanh toán.
- Quy tắc hết hạn 10 phút và ràng buộc chống trùng đã được áp dụng trong code. Đã xác minh build solution, 104 unit tests và hai test tích hợp PostgreSQL cho đặt đồng thời/hết hạn. Có thể chạy test tích hợp bằng biến `RUN_POSTGRES_INTEGRATION_TESTS=1` và connection PostgreSQL mẫu.

| Bước                                  | Trình tự công việc                                                                                                                                                                                         | Điều kiện hoàn tất để chuyển bước                                                                                                                  |
| --------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------ |
| 1. Rà soát nghiệp vụ                | Dựa trên phạm vi MVP đã chốt, thống nhất luồng người dùng đầu-cuối, giá, vòng đời booking, thời hạn giữ chỗ, hết hạn và các trường hợp cạnh tranh.                              | Workflow và quy tắc nghiệp vụ nhất quán; thời hạn giữ chỗ và kết quả các trường hợp biên được xác định.                              |
| 2. Đồng bộ thiết kế và kiểm thử | Cập nhật ERD theo quyết định nghiệp vụ; hoàn thiện wireframe tối thiểu; viết tiêu chí nghiệm thu/test case theo luồng; review tính nhất quán, rồi commit các kết quả đã hoàn thành. | Tài liệu, luồng, schema, wireframe và tiêu chí nghiệm thu nhất quán; solution build được; lịch sử commit phản ánh các thay đổi thực tế. |

### Quy tắc ghi nhận đóng góp

- Sau khi từng hạng mục hoàn tất và được commit, cập nhật phần đóng góp theo công việc thực tế đã làm; xác nhận với thành viên liên quan, không suy đoán chỉ từ tên tác giả commit.
- Mọi thay đổi code cần build/test phù hợp và được review trước khi nhập nhánh chính; không đưa thông tin kết nối hoặc bí mật vào repository.

## Cấu trúc thư mục

```text
.
├── README.md
├── .gitignore
├── .dockerignore
├── .env.example
├── Dockerfile
├── docker-compose.yml
├── docs/
│   └── ...
├── diagrams/                          # ERD, C4, workflow, use case, wireframe
│   ├── README.md
│   ├── ERD.md
│   └── *.drawio
├── SportsCourtBooking.sln
├── frontend/                          # Tầng giao diện
│   ├── README.md
│   ├── SportsCourtBooking.Web/
│   └── SportsCourtBooking.Desktop/
├── backend/                           # Nghiệp vụ, dữ liệu và kiểm thử
│   ├── README.md
│   ├── src/
│   │   ├── SportsCourtBooking.Application/
│   │   ├── SportsCourtBooking.Domain/
│   │   └── SportsCourtBooking.Infrastructure/
│   └── tests/
│       └── SportsCourtBooking.Tests/
├── database/
│   ├── README.md
│   └── migrations/
```

### Vai trò các thư mục

- `docs/`: Báo cáo, checklist và tài liệu tham khảo.
- `diagrams/`: Toàn bộ sơ đồ phân tích, thiết kế: ERD (`ERD.md` và `05_ERD.drawio`), C4, workflow, use case, wireframe.
- `frontend/`: `SportsCourtBooking.Web/` chứa ứng dụng MVC (controller, Razor views, tài nguyên tĩnh); `SportsCourtBooking.Desktop/` chứa ứng dụng quản trị WinForms.
- `backend/`: Các project Application, Domain, Infrastructure phân chia trách nhiệm nghiệp vụ và tích hợp; `tests/` chứa project kiểm thử xUnit.
- `SportsCourtBooking.sln`: Solution .NET 8 gom cả hai phần, đặt ở thư mục gốc.
- `database/`: Tài liệu và tài sản liên quan đến cơ sở dữ liệu. Lịch sử migration thực tế của EF Core nằm trong `backend/src/SportsCourtBooking.Infrastructure/Data/Migrations`.
- `Dockerfile`, `docker-compose.yml`, `.dockerignore`, `.env.example`: cấu hình chạy ứng dụng web, PostgreSQL và pgAdmin bằng Docker; `.env` là file cục bộ của từng máy, không đưa lên repository.

Các bước chạy Docker bên dưới chạy toàn bộ hệ thống: web + PostgreSQL + pgAdmin. Lần đầu khởi động, ứng dụng tự tạo database và chạy migration.

## Chạy bằng Docker

Dự án có sẵn cấu hình Docker để mọi thành viên chạy cùng một môi trường (web ASP.NET Core + PostgreSQL), không cần cài .NET SDK hay PostgreSQL trên máy.

### Yêu cầu

- Docker Desktop (Windows cần bật WSL 2) và đã mở lên, đợi trạng thái **Engine running**.

### Các bước chạy

1. Clone hoặc `git pull` repo, mở terminal tại **thư mục gốc** (nơi có `docker-compose.yml`).
2. Tạo file `.env` từ file mẫu:
   ```bash
   copy .env.example .env      # Windows (PowerShell dùng được cả: cp .env.example .env)
   ```
3. Mở `.env`, đặt `POSTGRES_PASSWORD` và `PGADMIN_PASSWORD` (không dùng ký tự `;` `=` `$`; mật khẩu chỉ dùng trên máy mình).
4. Chạy:
   ```bash
   docker compose up --build
   ```
5. Đợi log hiện `Database đã sẵn sàng.` (lần đầu có thể mất vài chục giây để PostgreSQL khởi động), rồi mở [http://localhost:5101](http://localhost:5101).

### Tài khoản mẫu (chỉ dùng để thử trên máy)

| Vai trò         | Email                     | Mật khẩu       |
| ---------------- | ------------------------- | ---------------- |
| Quản trị viên | `admin@sportscourt.vn`  | `Admin@123`    |
| Khách hàng     | `khachhang@gmail.com`   | `Customer@123` |
| Chủ Sân        | `chusan@sportscourt.vn` | `Owner@123`    |

Bạn cũng có thể tự đăng ký tài khoản Khách hàng ở trang **Tạo tài khoản**. Đăng nhập xong, khách hàng vào **Lịch đặt của tôi** để xem đơn vừa tạo; tài khoản quản trị viên đăng nhập ở ứng dụng WinForms bên dưới.

### Chạy ứng dụng quản trị WinForms

Cần Windows và .NET 8 SDK; PostgreSQL trong Docker phải đang chạy và web đã khởi động ít nhất một lần để tạo database. Ứng dụng tự đọc kết nối từ file `.env`:

```powershell
dotnet run --project frontend/SportsCourtBooking.Desktop
```

Chi tiết xem [README của Desktop](frontend/SportsCourtBooking.Desktop/README.md).

### Lệnh thường dùng

| Mục đích                                       | Lệnh                         |
| ------------------------------------------------- | ----------------------------- |
| Chạy nền, không chiếm terminal                | `docker compose up -d`      |
| Dừng và xóa container                          | `docker compose down`       |
| Dừng và **xóa luôn dữ liệu database** | `docker compose down -v`    |
| Xem log                                           | `docker compose logs -f`    |
| Build lại sau khi đổi code                     | `docker compose up --build` |

### Xem dữ liệu bằng pgAdmin

1. Chạy `docker compose up` và đợi log hiện `Database đã sẵn sàng.`
2. Mở [http://localhost:5050](http://localhost:5050), đăng nhập bằng `PGADMIN_EMAIL` và `PGADMIN_PASSWORD` trong `.env`.
3. Chuột phải **Servers → Register → Server**, tab **Connection** điền:

| Ô                   | Giá trị                                                                 |
| -------------------- | ------------------------------------------------------------------------- |
| Host                 | `db` (không phải `localhost`, vì pgAdmin chạy trong mạng Docker) |
| Port                 | `5432`                                                                  |
| Maintenance database | `POSTGRES_DB` trong `.env` (mặc định `sportscourt`)              |
| Username / Password  | `POSTGRES_USER` / `POSTGRES_PASSWORD` trong `.env`                  |

4. Mở **Servers → (tên server) → Databases → sportscourt → Schemas → public → Tables**, chuột phải bảng → **View/Edit Data → All Rows**.

Tên bảng và cột do EF Core tạo theo dạng chữ hoa đầu (`"Users"`, `"Courts"`, `"Bookings"`...), nên khi viết SQL phải đặt trong dấu nháy kép, ví dụ `SELECT * FROM "Courts";`.

Muốn kết nối bằng công cụ cài trên máy (DBeaver, DataGrip...): host `localhost`, port `5432`, cùng user/mật khẩu như trên.

### Tạo migration PostgreSQL

`InitialSchema` là baseline cho schema hiện tại. Database mới sẽ tự chạy migration khi ứng dụng khởi động. Để tạo migration cho thay đổi model tiếp theo (cần .NET 8 SDK và `dotnet-ef` phiên bản 8):

```bash
dotnet ef migrations add TenThayDoi --project backend/src/SportsCourtBooking.Infrastructure --startup-project frontend/SportsCourtBooking.Web --output-dir Data/Migrations
```

Commit các file migration cùng thay đổi model. Ứng dụng sẽ áp dụng migration mới khi khởi động; không sửa schema trực tiếp bằng SQL hoặc `EnsureCreated` thay cho migration.

Khi khởi động, ứng dụng tự áp dụng migration. Nếu phát hiện đầy đủ 8 bảng cốt lõi đã có từ trước nhưng chưa có lịch sử migration, ứng dụng ghi nhận `InitialSchema` làm baseline thay vì tạo lại bảng; database một phần sẽ dừng khởi động để tránh áp dụng sai. Hãy sao lưu database trước khi nâng cấp. Baseline ghi nhận cấu trúc hiện tại, không tái tạo lịch sử theo thứ tự các thay đổi cũ. Không dùng `docker compose down -v` để xử lý migration vì lệnh đó xóa volume database.

### Lưu ý

- **Không commit file `.env`** (đã nằm trong `.gitignore`); chỉ commit `.env.example`.
- Đã đặt `POSTGRES_PASSWORD` rồi thì đừng đổi giữa chừng; muốn đổi phải chạy `docker compose down -v` rồi chạy lại. Nếu trước đây bạn từng chạy bản cũ của dự án (dùng SQL Server), cũng nên chạy `docker compose down -v` một lần để xóa container và dữ liệu cũ.
- Web kết nối PostgreSQL qua biến `ConnectionStrings__DefaultConnection` trong `docker-compose.yml`. Khi chạy ngoài Docker (`dotnet run`), `appsettings.json` chỉ có host, database và user (không lưu mật khẩu); hãy đặt biến môi trường `ConnectionStrings__DefaultConnection` kèm mật khẩu, ví dụ `Host=localhost;Port=5432;Database=sportscourt;Username=postgres;Password=...`, và nhớ chạy `docker compose up -d db` trước.
- Nếu container `db` không chạy, kiểm tra `docker compose logs db`.
- Chạy kiểm thử: `dotnet test SportsCourtBooking.sln` (cần cài .NET 8 SDK).
- Chạy test PostgreSQL tích hợp: đặt `RUN_POSTGRES_INTEGRATION_TESTS=1` và `SPORTS_COURT_TEST_CONNECTION` tới database test; ví dụ PowerShell: `$env:RUN_POSTGRES_INTEGRATION_TESTS="1"; $env:SPORTS_COURT_TEST_CONNECTION="Host=localhost;Port=5432;Database=sportscourt;Username=postgres;Password=12345"; dotnet test SportsCourtBooking.sln`. Test sẽ tự tạo và dọn dữ liệu sân/người dùng riêng cho fixture.
- Nếu cổng `5101`, `5432` hoặc `5050` đã bị chương trình khác dùng, đổi số bên trái trong mục `ports` của `docker-compose.yml` (ví dụ `"5102:8080"`).
