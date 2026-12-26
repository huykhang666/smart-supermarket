# Thiết kế và triển khai giao diện Admin WPF

Triển khai phần quản trị Smart Supermarket trong `Desktop.Wpf`. Dùng Admin WinForms (`Desktop/MainForm.cs` và `Desktop/Views`) để đối chiếu quy trình và chức năng. Dùng WPF nhân viên do chủ dự án xây dựng làm mẫu thiết kế. Hiện Admin WPF đã có 8 mục tương ứng trong tổng số 15 mục trên menu WinForms. Một số trang đang chia sẻ với nhân viên và cần bổ sung thao tác quản trị.

## Phạm vi triển khai

- Sửa XAML, điều hướng, trạng thái giao diện, model phía client và kết nối dịch vụ trong `Desktop.Wpf`. Dùng API, database, phân quyền và dịch vụ sẵn có. Giữ nguyên mã nguồn Backend và WinForms, endpoint, schema và hợp đồng dữ liệu.
- Trước khi sửa mỗi màn, đọc view WinForms, liệt kê tab, nút, bộ lọc, menu ngữ cảnh, hộp thoại và thao tác bàn phím. Đối chiếu từng thao tác với trang WPF và kiểm tra route, payload, response, vai trò trong controller. Bổ sung những mục còn thiếu khi tìm được luồng phù hợp.
- Nếu WinForms chỉ hiển thị thông báo, dùng dữ liệu mẫu hoặc có nút chưa xử lý, xác minh API hoặc dịch vụ trước khi triển khai. Khi thiếu, ghi rõ tên thao tác và phần còn vướng. Với thao tác ghi, chỉ báo thành công sau khi API hoặc dịch vụ xác nhận.
- Giữ các luồng đang hoạt động của WPF nhân viên. Màn dùng chung có thể mở rộng theo vai trò, với đúng quyền từ backend. Kiểm tra cả Admin và Staff trước khi bàn giao.

## Mẫu giao diện bắt buộc

- Lấy `Desktop.Wpf/Views/Windows/EmployeeMainWindow.xaml` làm mẫu cho khung Admin. Giữ mẫu logo, thanh tiêu đề, sidebar thu gọn, icon, tooltip, trạng thái mục đang chọn và vùng nội dung. Với 15 mục, chia nhóm Bán hàng, Hàng hóa & Kho, Khách hàng & Khuyến mãi, Quản trị. Cho sidebar cuộn khi thiếu chiều cao.
- Dùng `DashboardPage.xaml` làm mẫu thẻ KPI, `OrdersPage.xaml` và `ProductsPage.xaml` làm mẫu bộ lọc/bảng. Dùng các hộp thoại tiền mặt, xác nhận quản lý và xem hóa đơn WPF làm mẫu cửa sổ con. Tận dụng `Resources/Colors.xaml`, `Resources/Components.xaml` và các style dùng chung.
- **Cột nội dung ngắn căn giữa cả header và cell**, gồm mã, ngày giờ, số lượng, đơn giá, tổng tiền và badge trạng thái. Tên hoặc mô tả dài căn trái, ưu tiên cột co giãn. Nếu cần rút gọn, có dấu ba chấm và tooltip đầy đủ. Tránh cột rộng bất thường đẩy các cột còn lại về cuối bảng.
- Ô ngày dùng dạng ngắn `dd/MM/yyyy` và đủ chỗ cho icon lịch. Dropdown có hướng dẫn khi chưa chọn, hiển thị đang tải, trống hoặc lỗi rõ ràng. Vùng bảng/kết quả trống có thông báo căn giữa. Lỗi dài đặt riêng để thanh nút và bộ lọc giữ vị trí.
- Kiểm tra trực quan ở cửa sổ lớn và kích thước tối thiểu, có dữ liệu thật hoặc dữ liệu preview cục bộ dài, có scroll hợp lý và tiêu đề không bị cắt. Mẫu bảng chuẩn là **Giao dịch gần nhất** trong Dashboard WPF.

## Các trang hiện có cần hoàn thiện

| Mục | Checklist triển khai | Mã WinForms tham chiếu |
| --- | --- | --- |
| **1. Dashboard** | Thẻ KPI doanh thu, số đơn, khách hàng, cảnh báo. Đối chiếu biểu đồ, danh sách giao dịch và phần AI. Gắn nhãn đúng phạm vi ngày, ca và chi nhánh. Có làm mới và thông báo tải lỗi. | `DashboardView.cs` |
| **2. Sản phẩm** | Tìm theo tên/mã, lọc danh mục và trạng thái, xem bảng/thẻ, xem chi tiết, thêm và chỉnh sửa theo thao tác/API đã xác minh, xuất Excel, in tem barcode. Dùng bộ chọn danh mục và nhà cung cấp hiện có. | `ProductsView.cs`, `Desktop/AddProductForm.cs`, `Desktop/Forms/FormBarcodeLabelPrint.cs` |
| **3. Nhập hàng** | Giữ quét barcode và chọn nhà cung cấp. Bổ sung danh sách phiếu, tìm/lọc, xem chi tiết, tạo phiếu, thêm dòng, số lượng, giá nhập, hạn dùng, xác nhận và xử lý/xóa nháp theo quyền. Khi tạo phiếu rồi lỗi ở bước sau, hiển thị mã phiếu và kiểm tra trạng thái trước khi cho gửi lại. | `ImportGoodsView.cs`, `ImportReceiptsView.cs`, `CreateImportReceiptForm.cs` |
| **4. Kiểm kê & Cân bằng** | Dùng lại tạo phiên, quét/thực đếm, lý do lệch, xóa dòng, làm mới và lịch sử. Kiểm tra hoàn tất, đối soát, trạng thái phiên và xuất Excel/PDF theo dịch vụ hiện có. | `StockAuditView.cs`, `CreateStockAuditForm.cs`, `AuditHistoryDialog.cs`, `SelectLossReasonForm.cs` |
| **5. Bán hàng POS** | Dùng lại quét và giỏ, đơn tạm, chọn voucher, thanh toán, in K80 và đổi/trả. Đối chiếu phím tắt, quyền duyệt xóa/hủy và kết quả thanh toán. Giữ giỏ khi API báo lỗi. | `PosScanView.cs`, `Desktop/Forms/FormParkedOrders.cs`, `Desktop/Forms/FormPosReturn.cs` |
| **6. Đơn hàng** | Tìm và lọc ngày/trạng thái, xem chi tiết, xem/in lại hóa đơn, xuất đúng định dạng, hủy có lý do và duyệt theo quyền hiện có. Làm mới trạng thái từ phản hồi sau giao dịch. | `OrdersView.cs` |
| **7. Trợ lý AI** | Giữ ba tab dự báo nhập hàng, báo cáo doanh thu và phân tích sản phẩm. Rà bộ lọc, kiểm tra ngày bắt đầu/kết thúc, trạng thái đang xử lý, lỗi và kết quả. Kiểm tra quyền từng endpoint. | `AiCopilotView.cs` |
| **8. Cài đặt** | Giữ máy in, khổ giấy, VietQR, giao diện và kiểm tra API. Đối chiếu cấu hình siêu thị/VAT, nhật ký hệ thống, sao lưu và khôi phục với chức năng thực. Hiển thị trạng thái tương ứng với khả năng backend hoặc cấu hình cục bộ. | `SettingsView.cs`, `Desktop/Services` |

## Các trang quản trị cần bổ sung

| Mục | Checklist triển khai | Mã WinForms tham chiếu |
| --- | --- | --- |
| **9. Danh mục** | Cây cha–con, chọn node để xem chi tiết, thêm danh mục cha/con, sửa, xóa có xác nhận, làm mới cây. Kiểm tra ràng buộc với danh mục có con hoặc sản phẩm. Một số nút WinForms chỉ hiện thông báo. | `CategoriesView.cs` |
| **10. Nhà cung cấp** | Danh sách, tìm kiếm, thêm/sửa, xem chi tiết và sản phẩm liên kết. Đối chiếu cập nhật trạng thái, xóa và các thao tác khác với controller. Nút nhập CSV trong WinForms chỉ hiện thông báo, xác minh đường xử lý trước khi làm. | `SuppliersView.cs`, `Desktop/AddSupplierForm.cs` |
| **11. Quản lý tồn kho & HSD** | Tạo mục quản lý tồn riêng, dùng lại bảng Kho/HSD WPF. Có danh sách tồn, trạng thái đủ/sắp hết/hết hàng, lô cận hoặc hết hạn, vị trí kệ, làm mới, xuất và lối vào kiểm kê nhanh. Đối chiếu điều chỉnh/chuyển kho để xác định thao tác thực đã có. | `InventoryView.cs`, `InventoryAdjustForm.cs` |
| **12. Khách hàng Loyalty** | Danh sách và tra cứu, thêm khách, xem hồ sơ, hạng và điểm. Kiểm tra cập nhật, lịch sử giao dịch hoặc tích điểm với các endpoint sẵn có trước khi đưa vào. | `CustomersView.cs`, `AddCustomerForm.cs` |
| **13. Khuyến mãi** | Tab Chương trình & Voucher có danh sách/làm mới, tạo/xóa, nhập/xuất Excel. Tab Hàng cận hạn có danh sách lô, thêm/xóa quy tắc giảm giá và gợi ý AI. Đối chiếu điều kiện và thời hạn với POS. | `PromotionsView.cs` |
| **14. Báo cáo** | Bốn tab doanh thu và lợi nhuận gộp, top bán chạy, tồn kho/cận hạn và đối soát két. Đối chiếu lọc ngày, mốc nhanh 7/30 ngày, top theo điều kiện, lô cận/quá hạn, hàng chậm luân chuyển, ca theo ngày, xuất Excel và báo cáo Z/PDF. | `ReportsView.cs`, `Desktop/Services/ExcelExportService.cs`, `Desktop/Services/ShiftReportPdfService.cs` |
| **15. Nhân viên & Ca trực** | Cấp tài khoản Staff ngay trong WPF, danh sách nhân viên, trạm POS online, danh sách/lịch sử ca, chấm công theo dữ liệu thực. Đối chiếu luồng cập nhật và quản lý trạng thái tài khoản với API đúng quyền. Trạng thái mẫu trong WinForms cần được nhận diện trước khi chuyển giao diện. | `EmployeesView.cs`, `AddEmployeeForm.cs`, `AdminUsersView.cs` |

Các đường dẫn view viết ngắn trong hai bảng nằm trong `Desktop/Views`. Kiểm tra hàm được gắn thực sự từ `Desktop/MainForm.cs` trước khi dùng một form làm chuẩn.

## Đối chiếu kết nối

- Bắt đầu từ `Desktop.Wpf/Services/ApiService.cs` và `AuthService.cs`. Tái sử dụng JWT, địa chỉ API, thông tin người dùng và chi nhánh đang đăng nhập. Kiểm tra riêng 401, 403, lỗi mạng và dữ liệu trống.
- Các nhóm route cần đọc trong `Backend/Features` gồm `/api/v1/categories`, `/api/v1/suppliers`, `/api/products`, `/api/import-receipts`, `/api/inventory`, `/api/v1/inventory/shelf-life`, `/api/stock-audit`, `/api/v1/orders`, `/api/v1/customers`, `/api/v1/promotions`, `/api/v1/discount-rules`, `/api/v1/reports`, `/api/employees`, `/api/v1/shifts/sessions` và `/api/admin/users`. Đây là các route gốc để tra controller, mỗi thao tác phải dùng đúng route con, method và quyền.
- Kiểm tra riêng nút **Cấp tài khoản Staff** với luồng tạo người dùng/nhân viên thực. Nghiệm thu bằng cách đăng nhập WPF bằng tài khoản Staff vừa tạo trên môi trường thử nghiệm và mở màn yêu cầu JWT.

## Thứ tự và bàn giao

1. **Khung Admin và Nhân viên & Ca trực.** Mở đúng trang theo menu, cấp được tài khoản Staff qua API hiện có.
2. **Danh mục, Nhà cung cấp và Sản phẩm.** Kiểm tra cây danh mục, form dữ liệu, lựa chọn liên kết và tra cứu.
3. **Tồn kho, Nhập hàng và Kiểm kê.** Đi trọn luồng phiếu nhập → tồn/lô → kiểm kê → đối soát, kiểm tra cả nhánh lỗi và thử lại.
4. **Khách hàng, Khuyến mãi, POS và Đơn hàng.** Kiểm tra áp dụng ưu đãi, lập hóa đơn, hủy, hoàn tiền và in lại.
5. **Dashboard, Báo cáo, AI và Cài đặt.** Kiểm tra phạm vi và số liệu, các nút lọc/xuất, trạng thái lỗi và quyền theo vai trò.

Build `Desktop.Wpf/Desktop.Wpf.csproj`. Mở các màn bằng Admin, chạy lại những màn dùng chung bằng Staff và chụp ảnh ít nhất khung Admin, một danh sách có dữ liệu và một hộp thoại. Bàn giao checklist theo màn, ghi rõ thao tác đã chạy, API/dịch vụ đã dùng, lỗi còn lại và mục cần dữ liệu hoặc thiết bị để kiểm tra tiếp. Với mỗi mục bị chặn, ghi tên nút và kết quả đối chiếu để chủ dự án có thể quyết định riêng.
