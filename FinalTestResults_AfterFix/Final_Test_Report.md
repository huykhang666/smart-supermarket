# Final Test Report — Smart Supermarket

**Thời điểm ghi nhận:** 2026-12-27 23:24 +07:00  
**Commit nền:** `2e0bcee68676dbd7b530eafb0096e39d05f95a65`  
**Cấu hình yêu cầu:** Release x64  
**Môi trường:** Windows; .NET SDK 11.0.100 đang được chọn; .NET 10 projects; LocalDB `MSSQLLocalDB` có cài nhưng không truy cập được cấu hình instance.

## Kết quả tổng hợp

| Trạng thái | Số ca |
|---|---:|
| Đạt | 0 |
| Không đạt | 0 |
| Chưa chạy | 11 |
| Xác minh một phần | 4 |
| **Tổng** | **15** |

“Xác minh một phần” nghĩa là đã đối chiếu mã nguồn và sửa theo nguyên nhân thấy trong mã, nhưng chưa chạy nghiệm thu end-to-end trên SQL Server/UI/in preview. Không có ca nào được đánh dấu Đạt dựa trên kết quả cũ.

## Danh sách ca kiểm thử

| Mã | Kết quả thực tế | Trạng thái | Giới hạn / minh chứng |
|---|---|---|---|
| TC01 | Chưa chạy; prompt được cung cấp không có bước và tiêu chí chi tiết của ca này. | Chưa chạy | Cần đặc tả TC01. |
| TC02 | Chưa chạy; prompt được cung cấp không có bước và tiêu chí chi tiết của ca này. | Chưa chạy | Cần đặc tả TC02. |
| TC03 | Chưa chạy; prompt được cung cấp không có bước và tiêu chí chi tiết của ca này. | Chưa chạy | Cần đặc tả TC03. |
| TC04 | Sửa lọc từ khóa + danh mục + trạng thái ở danh sách bảng, lọc AND trên tập kết quả đã tải và bỏ qua phản hồi cũ. Chưa đối chiếu với SQL hoặc chạy GUI. | Xác minh một phần | `Desktop/Views/ProductsView.cs`; LocalDB unavailable; chưa có ảnh. |
| TC05 | Chưa chạy; prompt được cung cấp không có bước và tiêu chí chi tiết của ca này. | Chưa chạy | Cần đặc tả TC05. |
| TC06 | Chưa chạy; prompt được cung cấp không có bước và tiêu chí chi tiết của ca này. | Chưa chạy | Cần đặc tả TC06. |
| TC07 | Chưa chạy; prompt được cung cấp không có bước và tiêu chí chi tiết của ca này. | Chưa chạy | Cần đặc tả TC07. |
| TC08 | Chưa chạy; prompt được cung cấp không có bước và tiêu chí chi tiết của ca này. | Chưa chạy | Cần đặc tả TC08. |
| TC09 | Chưa chạy; prompt được cung cấp không có bước và tiêu chí chi tiết của ca này. | Chưa chạy | Cần đặc tả TC09. |
| TC10 | Chưa chạy; prompt được cung cấp không có bước và tiêu chí chi tiết của ca này. | Chưa chạy | Cần đặc tả TC10. |
| TC11 | Hộp thoại POS đã thay raw response bằng thông điệp theo status/API message; HTTP 401/403/409/4xx/5xx có nhánh riêng. Chưa gửi request vượt tồn trên DB test để xác minh không tạo đơn/không đổi tồn. | Xác minh một phần | `Desktop/Views/PosOrderForm.cs`; chưa có ảnh. |
| TC12 | Thêm mã thế hệ yêu cầu để chỉ lượt tải mới nhất được tiếp tục cập nhật bảng/trạng thái sau await. Chưa thử chuyển màn hình liên tục, refresh, đăng xuất hoặc xuất Excel. | Xác minh một phần | `Desktop/Views/OrdersView.cs`; chưa có ảnh. |
| TC13 | Chưa chạy; prompt được cung cấp không có bước và tiêu chí chi tiết của ca này. | Chưa chạy | Cần đặc tả TC13. |
| TC14 | Chiều cao cuộn K80 được tính từ các bước render và `MeasureString` của tên sản phẩm. Chưa mở PrintPreviewDialog thật hoặc in trên máy in. | Xác minh một phần | `Desktop/Services/ThermalBillPrinterService.cs`; chưa có ảnh. |
| TC15 | Chưa chạy benchmark 1.000/5.000/10.000 đơn; không có số liệu mới. | Chưa chạy | API/LocalDB không chạy được trong phiên này; xem `TC15_Result.md`. |

## Build và kiểm thử

- `dotnet build SmartSupermarket.slnx -c Release -p:Platform=x64 --no-restore ...` thất bại: solution không khai báo cấu hình `Release|x64` (MSB4126).
- Build solution Release và Desktop Release x64 tiếp theo bị chặn ở Roslyn/MSBuild: `Access to the path '\\.\pipe\LOCAL\dotnet_<id>' is denied` (MSB3883). Đây là lỗi môi trường build, chưa phải bằng chứng mã compile thành công hay thất bại.
- `dotnet restore Tests\Tests.csproj --ignore-failed-sources --disable-parallel` hoàn tất; cảnh báo NU1900 vì không truy cập được NuGet vulnerability service.
- `dotnet test Tests\Tests.csproj -c Release --no-restore ...` dừng trước khi chạy test do cùng lỗi named pipe khi biên dịch Backend. Không có số test pass/fail.
- `sqllocaldb info MSSQLLocalDB` báo không đọc được registry cấu hình instance. Không kết nối hoặc ghi dữ liệu vào database nào.
- `git diff --check` không báo lỗi khoảng trắng.

## Giới hạn

Không có test case đầy đủ cho TC01–TC03, TC05–TC10 và TC13 trong file prompt nhận được. Không có test data, database LocalDB khả dụng, screenshot UI hoặc máy in vật lý trong phiên này. Thư mục `Evidence/` ghi rõ minh chứng nào còn thiếu; không tạo ảnh thay thế.

File báo cáo Word gốc không nằm trong các đầu vào được cung cấp, nên chưa thể chỉ ra số trang/hình/bảng cụ thể cần thay. Khi cập nhật Word, dùng ảnh mới cho TC04, TC11, TC12 và ba mẫu preview TC14; chỉ cập nhật số liệu TC15 sau khi đo lại trên cùng cấu hình và dữ liệu.

