# Sơ đồ

Thư mục này chỉ chứa các sơ đồ phân tích và thiết kế. File `.drawio` mở bằng [diagrams.net](https://app.diagrams.net/) hoặc extension Draw.io Integration trong VS Code.

| File | Nội dung | Trạng thái so với code |
|---|---|---|
| [ERD.md](./ERD.md) | ERD dạng Mermaid (xem được trên GitHub), bảng quan hệ, ràng buộc, giá trị enum. | Dựng từ code ngày 09/12/2026. |
| [05_ERD.drawio](./05_ERD.drawio) | Bản vẽ ERD có thể chỉnh sửa, cùng nội dung với `ERD.md`. | Dựng từ code ngày 09/12/2026. |
| [01_C4_Context.drawio](./01_C4_Context.drawio) | Bối cảnh hệ thống và các tác nhân/dịch vụ bên ngoài. | Thiết kế ban đầu, chưa đối chiếu lại. |
| [02_C4_Container.drawio](./02_C4_Container.drawio) | Các container chính và cách chúng giao tiếp. | Thiết kế ban đầu, chưa đối chiếu lại. |
| [03_Workflow.drawio](./03_Workflow.drawio) | Quy trình tìm sân, giữ chỗ, thanh toán và xử lý đơn. | Thiết kế ban đầu, chưa đối chiếu lại. |
| [04_UseCase.drawio](./04_UseCase.drawio) | Use case theo vai trò khách hàng, chủ sân và quản trị viên. | Thiết kế ban đầu, chưa đối chiếu lại. |
| [07_UI_Wireframe.drawio](./07_UI_Wireframe.drawio) | Prototype các màn hình web MVP. Mô tả luồng UI nằm ở [docs/07_UI_Wireframe.md](../docs/07_UI_Wireframe.md). | Wireframe ban đầu; giao diện khách hàng đã được thiết kế lại. |

## Cập nhật ERD khi đổi schema

Khi thêm hoặc sửa thực thể trong `backend/src/SportsCourtBooking.Domain/Entities/` hoặc cấu hình trong `AppDbContext.cs`, cập nhật cả `ERD.md` và `05_ERD.drawio` cho khớp. Hai file này là nơi duy nhất mô tả mô hình dữ liệu; không sao chép sang tài liệu khác.
