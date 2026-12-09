# Database

Tài liệu và tài sản của cơ sở dữ liệu PostgreSQL.

- Mô hình dữ liệu (ERD, quan hệ, ràng buộc): [diagrams/ERD.md](../diagrams/ERD.md) và [diagrams/05_ERD.drawio](../diagrams/05_ERD.drawio).
- Migration EF Core thực tế: `backend/src/SportsCourtBooking.Infrastructure/Data/Migrations/`. Ứng dụng tự chạy migration khi khởi động.
- Các ràng buộc PostgreSQL không biểu diễn được bằng EF Core (ví dụ `EXCLUDE` chống đặt trùng giờ bằng `btree_gist`) nằm trong `backend/src/SportsCourtBooking.Infrastructure/Data/*SchemaExtensions.cs`.
- `migrations/`: chỗ dành cho script SQL thủ công nếu sau này cần; hiện chưa có file nào.
