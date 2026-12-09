# Backend tests

Project `SportsCourtBooking.Tests/` dùng xUnit để kiểm thử tự động backend, bao gồm kiểm thử đơn vị cho quy tắc miền/use case và test tích hợp PostgreSQL.

Chạy suite thường:

```powershell
dotnet test SportsCourtBooking.sln
```

Bật test PostgreSQL trên database tạm riêng (PowerShell, chạy từ thư mục gốc repo):

```powershell
# Chạy riêng ba ca PostgreSQL
.\backend\tests\Run-PostgresTests.ps1

# Chạy toàn bộ suite, bao gồm ba ca PostgreSQL
.\backend\tests\Run-PostgresTests.ps1 -All
```

Yêu cầu: .NET 8 SDK, file `.env` có `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_DB`; PostgreSQL của dự án đang chạy tại `localhost:5432`. Tài khoản PostgreSQL cần quyền tạo database, áp dụng migration và extension `btree_gist`.

Script tự tạo database có tên `scbs_test_<GUID>`, chạy migration và chuẩn bị schema bằng code của ứng dụng. Hai biến tích hợp chỉ được đặt cho tiến trình chạy test. Database tạm được xóa trong `finally`, kể cả khi test thất bại; database demo và các container đang chạy được giữ nguyên.

Kết quả TRX lưu tại `artifacts/postgres-integration-results/`: `postgres-only.trx` cho ba ca riêng, `all-with-postgres.trx` cho toàn bộ suite. Các file `*-run.json` ghi nhận mã thoát và kết quả dọn database tạm.

Kết quả kiểm chứng ngày 22/11/2026: chạy riêng **2/2 ca PostgreSQL đạt**; chạy `-All` **111 pass, 0 fail, 0 skipped**. Lệnh thường `dotnet test` vẫn để ba ca PostgreSQL ở trạng thái bỏ qua khi chưa bật biến tích hợp.

Nếu đã tự chuẩn bị một database test riêng với đầy đủ migration và schema, có thể bật thủ công:

```powershell
$env:RUN_POSTGRES_INTEGRATION_TESTS="1"
$env:SPORTS_COURT_TEST_CONNECTION="Host=localhost;Port=5432;Database=<database_test_rieng>;Username=<user>;Password=<password>"
dotnet test SportsCourtBooking.sln
```

Test tích hợp kiểm tra chỉ một booking thành công khi hai khách đặt đồng thời cùng slot, booking quá hạn được chuyển sang `Expired` và nhả slot, cùng việc thao tác của Admin và Chủ sân xuất hiện chung trong lịch sử hoạt động. Không đặt biến tích hợp thì ba test này tự bỏ qua để suite unit có thể chạy độc lập.
