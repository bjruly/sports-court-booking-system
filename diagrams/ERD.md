# ERD – mô hình dữ liệu hiện tại

Sơ đồ này được dựng từ code, không phải từ thiết kế ban đầu:

- Thực thể: `backend/src/SportsCourtBooking.Domain/Entities/`
- Quan hệ, độ dài cột, chỉ mục, CHECK: `backend/src/SportsCourtBooking.Infrastructure/Data/AppDbContext.cs`
- Ràng buộc tạo bằng SQL khi khởi động: `backend/src/SportsCourtBooking.Infrastructure/Data/*SchemaExtensions.cs`

Bản vẽ có thể chỉnh sửa: [05_ERD.drawio](./05_ERD.drawio) (mở bằng diagrams.net hoặc extension Draw.io trong VS Code). Bản bên dưới render trực tiếp trên GitHub.

Dấu `?` sau tên cột nghĩa là cho phép `NULL`. Mọi bảng (trừ `ActivityRecords`) đều có thêm `CreatedAt` và `UpdatedAt?` từ `BaseEntity`; sơ đồ Mermaid lược bớt hai cột này cho gọn.

```mermaid
erDiagram
    Users ||--o{ Courts : "sở hữu"
    Users |o--o{ Facilities : "sở hữu (OwnerId?)"
    Users ||--o{ Vouchers : "phát hành"
    Users |o--o{ Bookings : "đặt (UserId?, null = vãng lai)"
    Users ||--o{ Reviews : "viết"
    Users |o--o{ Refunds : "yêu cầu / xử lý"
    Facilities |o--o{ Courts : "gồm (FacilityId?)"
    CourtTypes ||--o{ Courts : "phân loại"
    Courts ||--o{ Bookings : "được đặt"
    Courts ||--o{ Reviews : "được đánh giá"
    Vouchers |o--o{ Bookings : "áp dụng (VoucherId?)"
    Bookings ||--o| Payments : "thanh toán"
    Payments ||--o| Refunds : "hoàn tiền"
    Bookings |o--o| Reviews : "đánh giá (BookingId?)"

    Users {
        int Id PK
        string Email UK
        string FullName
        string PhoneNumber
        string PasswordHash
        enum Role "Customer=1, Staff=2, Admin=3, CourtOwner=4"
        bool IsActive
    }
    Facilities {
        int Id PK
        int OwnerId FK "null được"
        string Name
        string Address
        string PhoneNumber
        string Description "null được"
        string OpenTime
        string CloseTime
        string ImageUrl "null được"
        bool IsApproved
        bool IsActive
        string SuspensionReason "null được"
    }
    CourtTypes {
        int Id PK
        string Name
        string Description "null được"
    }
    Courts {
        int Id PK
        int OwnerId FK
        int FacilityId FK "null được"
        int CourtTypeId FK
        string Name
        string Location
        string District
        string Description "null được"
        string ImageUrl "null được"
        decimal PricePerHour
        int PeakStartHour
        decimal PeakSurcharge
        enum Status "Active=1, Maintenance=2, Inactive=3"
    }
    Vouchers {
        int Id PK
        int OwnerId FK
        string Code "duy nhất theo OwnerId"
        enum DiscountType "Percentage=1, FixedAmount=2"
        decimal DiscountValue
        date StartDate
        date EndDate
        int UsageLimit "null được"
        bool IsActive
    }
    Bookings {
        int Id PK
        int UserId FK "null được"
        int CourtId FK
        int VoucherId FK "null được"
        string GuestName "null được"
        string GuestPhone "null được"
        date BookingDate
        time StartTime
        time EndTime
        decimal TotalPrice
        string VoucherCode "null được"
        decimal DiscountAmount
        string Note "null được"
        enum Status "Pending=1, Confirmed=2, Cancelled=3, Completed=4, Expired=5"
        datetime ExpiresAt "null được"
        datetime CheckInAt "null được"
    }
    Payments {
        int Id PK
        int BookingId FK "duy nhất"
        decimal Amount
        string PaymentMethod
        string TransactionCode "null được"
        enum Status "Unpaid=1, Paid=2, Refunded=3, Failed=4, DemoPaid=5, DemoRefunded=6"
        datetime PaidAt "null được"
    }
    Refunds {
        int Id PK
        int PaymentId FK "duy nhất"
        decimal Amount
        string Reason
        enum Status "Pending=1, Completed=2, Failed=3, Rejected=4"
        datetime RequestedAt
        int RequestedByUserId FK "null được"
        datetime ProcessedAt "null được"
        int ProcessedByUserId FK "null được"
        string TransactionCode "null được"
        string RejectionReason "null được"
    }
    Reviews {
        int Id PK
        int UserId FK
        int CourtId FK
        int BookingId FK "duy nhất, null được"
        int Rating "1 đến 5"
        string Comment
        string OwnerReply "null được"
        datetime OwnerRepliedAt "null được"
        bool IsHidden
        string HiddenReason "null được"
        datetime HiddenAt "null được"
        bool IsReported
    }
    ActivityRecords {
        long Id PK
        int ActorId "không có FK"
        enum ActorRole "UserRole"
        string Action
        string Target
        datetime OccurredAtUtc
    }
```

## Quan hệ và hành vi khi xóa

Cột "Con" là bảng chứa khóa ngoại. `Restrict` nghĩa là không cho xóa bản ghi cha khi còn bản ghi con.

| Con | Khóa ngoại | Cha | Bắt buộc | Số lượng | Khi xóa cha |
|---|---|---|---|---|---|
| Facilities | OwnerId | Users | Không | nhiều – 0..1 | Restrict |
| Courts | OwnerId | Users | Có | nhiều – 1 | Restrict |
| Courts | FacilityId | Facilities | Không | nhiều – 0..1 | Restrict |
| Courts | CourtTypeId | CourtTypes | Có | nhiều – 1 | Restrict |
| Vouchers | OwnerId | Users | Có | nhiều – 1 | Restrict |
| Bookings | UserId | Users | Không (khách vãng lai) | nhiều – 0..1 | Restrict |
| Bookings | CourtId | Courts | Có | nhiều – 1 | Restrict |
| Bookings | VoucherId | Vouchers | Không | nhiều – 0..1 | Restrict |
| Payments | BookingId | Bookings | Có | 1 – 1 | **Cascade** |
| Refunds | PaymentId | Payments | Có | 1 – 1 | Restrict |
| Refunds | RequestedByUserId | Users | Không | nhiều – 0..1 | Restrict |
| Refunds | ProcessedByUserId | Users | Không | nhiều – 0..1 | Restrict |
| Reviews | UserId | Users | Có | nhiều – 1 | Restrict |
| Reviews | CourtId | Courts | Có | nhiều – 1 | **Cascade** |
| Reviews | BookingId | Bookings | Không | 1 – 0..1 | Restrict |

`ActivityRecords` không có khóa ngoại: nhật ký phải giữ nguyên mã tài khoản và đối tượng kể cả khi tài khoản hay đối tượng đó bị xóa.

## Ràng buộc và chỉ mục

| Bảng | Ràng buộc | Nội dung |
|---|---|---|
| Users | Duy nhất | `Email` |
| Courts | CHECK `ck_courts_peak_pricing` | `PeakStartHour` từ 6 đến 21 và `PeakSurcharge >= 0` |
| Vouchers | Duy nhất | (`OwnerId`, `Code`) |
| Vouchers | CHECK `ck_vouchers_values` | Phần trăm: 0 < giá trị ≤ 100; số tiền cố định: giá trị > 0 |
| Vouchers | CHECK `ck_vouchers_dates_and_usage` | `EndDate >= StartDate`; `UsageLimit` rỗng hoặc > 0 |
| Bookings | CHECK `ck_bookings_customer_identity` | Có `UserId`, hoặc có cả `GuestName` và `GuestPhone` |
| Bookings | CHECK `ck_bookings_voucher_discount` | Không có voucher thì `VoucherCode` rỗng và `DiscountAmount = 0`; có voucher thì phải có `VoucherCode` |
| Bookings | CHECK `ck_bookings_pending_expires_at` | Đơn `Pending` bắt buộc có `ExpiresAt` (tạo bằng SQL khi khởi động) |
| Bookings | EXCLUDE `ex_booking_reservations_no_overlap` | Cùng `CourtId` không được có hai khoảng giờ chồng nhau khi `Status` là `Pending` hoặc `Confirmed` (PostgreSQL `btree_gist`, tạo bằng SQL khi khởi động) |
| Payments | Duy nhất | `BookingId` |
| Refunds | Duy nhất | `PaymentId` |
| Reviews | Duy nhất | `BookingId` |
| Reviews | CHECK `ck_reviews_rating` | `Rating` từ 1 đến 5 |
| Reviews | CHECK `ck_reviews_owner_reply` | `OwnerReply` và `OwnerRepliedAt` cùng rỗng hoặc cùng có giá trị |
| ActivityRecords | Chỉ mục | (`OccurredAtUtc`, `Id`) và (`ActorRole`, `OccurredAtUtc`, `Id`) |

## Điểm cần biết khi đọc sơ đồ

- **Cơ sở và sân:** `Courts.FacilityId` cho phép rỗng. Sân chưa gắn cơ sở được gom theo cặp (loại sân, quận) khi hiển thị trên trang chủ.
- **Đặt hộ / khách vãng lai:** `Bookings.UserId` rỗng khi chủ sân đặt cho khách đến quầy (`OwnerController`); khi đó bắt buộc có `GuestName` và `GuestPhone`.
- **Thông báo:** không có bảng riêng; `NotificationService` tổng hợp từ các bảng ở trên.
- **Giờ đặt:** đặt theo ngày (`BookingDate`) và khoảng giờ (`StartTime`–`EndTime`) ngay trong `Bookings`; không có bảng chi tiết khung giờ.
- **Giá:** giá theo giờ nằm trong `Courts` (`PricePerHour`, cộng `PeakSurcharge` từ `PeakStartHour`); không có bảng quy tắc giá riêng.
- **Vai trò:** lưu trực tiếp trong `Users.Role` (enum), không có bảng `role`.
- **Trạng thái thanh toán:** `DemoPaid` và `DemoRefunded` dành cho cổng thanh toán mô phỏng; `PaymentStatusRules` coi `Paid` và `DemoPaid` đều là đã thanh toán.
