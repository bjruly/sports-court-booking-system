# Database migrations

Thư mục này chưa chứa script nào. Migration của dự án do EF Core quản lý và nằm ở `backend/src/SportsCourtBooking.Infrastructure/Data/Migrations/`; ứng dụng tự áp dụng khi khởi động.

Dùng thư mục này nếu cần lưu script SQL thủ công (ví dụ vá dữ liệu một lần) tách khỏi lịch sử migration của EF Core.
