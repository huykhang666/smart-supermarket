# Bug Fix Report — Smart Supermarket

**Commit nền:** `2e0bcee68676dbd7b530eafb0096e39d05f95a65`  
**Các thay đổi trước đó của người dùng được giữ nguyên:** AI, nhân viên và chấm công. Không commit/push.

| ID | Tệp / phương thức | Nguyên nhân và mức bằng chứng | Thay đổi | Kết quả sau sửa / còn thiếu |
|---|---|---|---|---|
| BUG-TC04 | `Desktop/Views/ProductsView.cs` — `LoadDataAsync`, `RenderCardView` | **Đã xác minh trong mã:** API trả các trang sản phẩm, nhưng bảng chỉ lọc từ khóa qua request; danh mục/trạng thái chỉ được áp dụng ở card view. Các lần request liên tiếp không có kiểm tra thứ tự phản hồi. | Áp dụng tìm tên/mã, category và status bằng AND trước khi thêm row; cập nhật DataStore với trạng thái thật; bỏ qua kết quả cũ theo request version; fallback DataStore dùng cùng bộ lọc. | Chưa xác minh số dòng/phân trang qua SQL, tình huống chuyển bộ lọc nhanh hoặc UI. API loader tải hết trang; màn hình hiện không có phân trang riêng. |
| BUG-TC12 | `Desktop/Views/OrdersView.cs` — `LoadOrdersAsync` | **Đã xác minh trong mã:** constructor và `VisibleChanged` có thể khởi phát tải trùng; phương thức xóa rồi nạp trực tiếp vào cùng grid/list, không chặn request cũ. | Thêm request version; sau các await, chỉ request mới nhất còn hiệu lực được cập nhật controls và thông báo trạng thái. | Chưa chạy chuỗi 10 lần chuyển màn hình, refresh song song, tạo đơn, export Excel hoặc kiểm tra API/SQL. |
| BUG-TC11 | `Desktop/Views/PosOrderForm.cs` — xử lý POST tạo đơn | **Đã xác minh trong mã:** response lỗi được nội suy nguyên văn vào hộp thoại (“Chi tiết: {body}”), làm lộ JSON/HTML. Controller trả lỗi nghiệp vụ qua `ApiResult<T>.Failure(message)`. | Parse message/title/detail/errors; phân loại 401, 403, 409, các 4xx và 5xx; khi không có message hợp lệ dùng thông báo an toàn; nhận diện lỗi thiếu tồn và hướng dẫn sửa giỏ. | Chưa chạy các HTTP 400/401/403/409/500 thật; chưa xác minh giao dịch vượt tồn không tạo đơn và không trừ kho. |
| BUG-TC14 | `Desktop/Services/ThermalBillPrinterService.cs` — `PrintOrPreview` | **Bằng chứng trong mã:** page height dùng heuristic theo độ dài ký tự trong khi renderer dùng `Graphics.MeasureString` và phần đầu/cuối có nhiều chiều cao cố định. Đây là nguyên nhân có khả năng cao; việc cắt cụ thể từ ảnh người dùng chưa được tái hiện bằng PrintPreview. | Tính chiều cao từ đúng các bước layout và chiều cao đo của tên sản phẩm; giữ khổ K80, lề, barcode, cảm ơn và ghi chú. | Chưa mở preview sau sửa; font/DPI driver, tên dài >100 ký tự và paper size giới hạn vẫn cần kiểm tra trên Windows/UI. |

## Lỗi công cụ / môi trường

- `Release|x64` không nằm trong solution configurations của `.slnx`; lệnh solution đó trả MSB4126.
- Các build/test tiếp theo bị Roslyn/MSBuild chặn bởi quyền named pipe `\\.\pipe\LOCAL\dotnet_<id>` (MSB3883). Không kết luận build mới thành công.
- LocalDB binary có mặt nhưng lệnh đọc instance `MSSQLLocalDB` lỗi registry. Không đổi connection string và không ghi database hiện có.

## Rủi ro còn mở

- TC04 cần test SQL độc lập cả hai trạng thái và mọi tổ hợp filter. `DataStore` là cache in-memory; cần xác nhận cách cache được cập nhật khi sản phẩm thay đổi từ màn hình khác.
- TC12 dùng “latest request wins”; cần thử vòng đời control đã dispose và luồng export khi tải đang diễn ra.
- TC11 parser chỉ lấy message từ ApiResult/ProblemDetails phổ biến; cần đối chiếu response thật của từng status.
- TC14 đo chiều cao dùng 100 DPI để khớp đơn vị PaperSize; cần xác nhận PrintPreview và máy in K80 thật vì driver có thể áp printable-area riêng.

