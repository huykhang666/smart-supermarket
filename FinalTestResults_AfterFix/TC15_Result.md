# TC15 — Kết quả xuất Excel

## Trạng thái

**Chưa chạy.** Không ghi số liệu giả.

| Quy mô | Số đơn trước | Thời gian export | Phản hồi UI | Tiến độ cuối | Số dòng file | Trạng thái |
|---:|---:|---:|---|---:|---:|---|
| 1.000 | — | — | — | — | — | Chưa chạy |
| 5.000 | — | — | — | — | — | Chưa chạy |
| 10.000 | — | — | — | — | — | Chưa chạy |

## Lý do

- Chưa thể chạy UI/đối chiếu SQL Server LocalDB: `sqllocaldb info MSSQLLocalDB` không đọc được registry cấu hình instance.
- Build/test mới bị lỗi quyền named pipe của Roslyn/MSBuild nên chưa có bản Release x64 được xác nhận để đo.
- Không có tệp Excel mới để kiểm tra số dòng và mã đơn.

Khi môi trường sẵn sàng, cần chạy warm-up riêng trước mỗi mức, giữ cố định cấu hình và ghi riêng thời gian export, độ phản hồi UI, progress cuối, số dòng thực tế và tập mã đơn đối chiếu với SQL.

